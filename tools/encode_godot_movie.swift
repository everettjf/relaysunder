// encode_godot_movie.swift — 从 Godot MJPEG AVI 帧生成 H.264 MP4。
// 学习顺序：参数校验 → AVI 帧索引 → 帧选择 → AVAssetWriter 写入。
// 使用：在 macOS 通过下方命令调用；输出路径存在时会被替换，详情见 tools/README.md。

// Convert Godot's MJPEG AVI movie to a compact H.264 MP4 using macOS system frameworks.
// Usage: swift tools/encode_godot_movie.swift input.avi output.mp4 first-frame frame-count stride fps
import Foundation
import AVFoundation
import ImageIO
import CoreGraphics
import CoreVideo

guard CommandLine.arguments.count == 7,
      let first = Int(CommandLine.arguments[3]),
      let count = Int(CommandLine.arguments[4]),
      let stride = Int(CommandLine.arguments[5]),
      let fps = Int32(CommandLine.arguments[6]),
      first >= 0, count > 0, stride > 0, fps > 0 else {
    fatalError("Usage: swift encode_godot_movie.swift input.avi output.mp4 first-frame frame-count stride fps")
}
let source = try Data(contentsOf: URL(fileURLWithPath: CommandLine.arguments[1]))
guard let marker = source.range(of: Data("movi".utf8)) else { fatalError("AVI has no movi list") }
func number(_ offset: Int) -> Int {
    Int(source[offset]) | Int(source[offset+1]) << 8 | Int(source[offset+2]) << 16 | Int(source[offset+3]) << 24
}
var frames: [Range<Int>] = []
var offset = marker.upperBound
while offset + 8 <= source.count {
    let size = number(offset + 4)
    guard size >= 0, offset + 8 + size <= source.count else { fatalError("Invalid AVI chunk") }
    let tag = String(decoding: source[offset..<offset+4], as: UTF8.self)
    if tag == "idx1" { break }
    if tag == "00db" || tag == "00dc" { frames.append(offset+8..<offset+8+size) }
    offset += 8 + size + size % 2
}
let selected = (0..<count).map { first + $0 * stride }
guard selected.last! < frames.count else { fatalError("Requested frame \(selected.last!) but movie has \(frames.count)") }
guard let firstSource = CGImageSourceCreateWithData(source.subdata(in: frames[selected[0]]) as CFData, nil),
      let firstImage = CGImageSourceCreateImageAtIndex(firstSource, 0, nil) else { fatalError("Cannot decode first JPEG frame") }
let width = firstImage.width, height = firstImage.height
let destination = URL(fileURLWithPath: CommandLine.arguments[2])
try? FileManager.default.removeItem(at: destination)
let writer = try AVAssetWriter(outputURL: destination, fileType: .mp4)
let settings: [String: Any] = [
    AVVideoCodecKey: AVVideoCodecType.h264,
    AVVideoWidthKey: width,
    AVVideoHeightKey: height,
    AVVideoCompressionPropertiesKey: [AVVideoAverageBitRateKey: 3_000_000]
]
let input = AVAssetWriterInput(mediaType: .video, outputSettings: settings)
input.expectsMediaDataInRealTime = false
let attributes: [String: Any] = [
    kCVPixelBufferPixelFormatTypeKey as String: Int(kCVPixelFormatType_32BGRA),
    kCVPixelBufferWidthKey as String: width,
    kCVPixelBufferHeightKey as String: height,
    kCVPixelBufferIOSurfacePropertiesKey as String: [:]
]
let adapter = AVAssetWriterInputPixelBufferAdaptor(assetWriterInput: input, sourcePixelBufferAttributes: attributes)
writer.add(input)
guard writer.startWriting() else { fatalError("Cannot start writer: \(String(describing: writer.error))") }
writer.startSession(atSourceTime: .zero)
for (index, frame) in selected.enumerated() {
    while !input.isReadyForMoreMediaData { Thread.sleep(forTimeInterval: 0.002) }
    guard let imageSource = CGImageSourceCreateWithData(source.subdata(in: frames[frame]) as CFData, nil),
          let image = CGImageSourceCreateImageAtIndex(imageSource, 0, nil) else { fatalError("Cannot decode JPEG frame \(frame)") }
    var optionalBuffer: CVPixelBuffer?
    guard let pool = adapter.pixelBufferPool,
          CVPixelBufferPoolCreatePixelBuffer(kCFAllocatorDefault, pool, &optionalBuffer) == kCVReturnSuccess,
          let buffer = optionalBuffer else { fatalError("Cannot allocate frame buffer") }
    CVPixelBufferLockBaseAddress(buffer, [])
    let bitmap = CGBitmapInfo.byteOrder32Little.rawValue | CGImageAlphaInfo.premultipliedFirst.rawValue
    guard let context = CGContext(data: CVPixelBufferGetBaseAddress(buffer), width: width, height: height,
                                  bitsPerComponent: 8, bytesPerRow: CVPixelBufferGetBytesPerRow(buffer),
                                  space: CGColorSpaceCreateDeviceRGB(), bitmapInfo: bitmap) else { fatalError("Cannot draw frame") }
    context.draw(image, in: CGRect(x: 0, y: 0, width: width, height: height))
    CVPixelBufferUnlockBaseAddress(buffer, [])
    guard adapter.append(buffer, withPresentationTime: CMTime(value: Int64(index), timescale: fps)) else {
        fatalError("Cannot append frame \(index): \(String(describing: writer.error))")
    }
}
input.markAsFinished()
let completed = DispatchSemaphore(value: 0)
writer.finishWriting { completed.signal() }
completed.wait()
guard writer.status == .completed else { fatalError("Movie failed: \(String(describing: writer.error))") }
print("GODOT_MOVIE_ENCODE_OK frames=\(count) fps=\(fps) size=\(width)x\(height) sourceFrames=\(frames.count) output=\(destination.path)")

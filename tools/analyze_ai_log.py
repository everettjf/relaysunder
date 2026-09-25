# analyze_ai_log.py — 汇总原生 AI 日志中的请求响应指标；只使用能配对的记录。
# 学习与使用：先读 summarize 的配对规则，再看文件末尾参数解析；输入游戏日志，输出统计或指定报告。
# 工具导航、依赖与副作用分类：tools/README.md；参与开发：CONTRIBUTING.md。

"""Summarize a native game's diagnostic log without inferring unlogged queue time.

Usage: python3 tools/analyze_ai_log.py LOG [--start-line N] [--output FILE]
Only batches with a matching response enter the acceptance denominator.
"""
import argparse
import collections
import json
import math
import pathlib
import re
import statistics

REQUEST = re.compile(r'OLLAMA_REQUEST unit=(\d+) team=(\d+) at=([\d.]+) (?:sinceRequest|schedulingAge)=([\d.]+) priority=([\d.]+) trigger=(.*)')
RESPONSE = re.compile(r'OLLAMA_APPLIED (\d+) latency=([\d.]+) inputTokens=(\d+) outputTokens=(\d+) prefill=([\d.]+)s generation=([\d.]+)s total=(\d+)')
REJECT = re.compile(r'OLLAMA_REJECT unit=(\d+) action=(\S+) target=(-?\d+) reason=(.*)')

# 按日志中的请求与响应关联计算指标；未配对记录不进入接受率分母，也不推测没有记录的排队耗时。
def summarize(lines):
    pending = []
    calls = []
    requests = []
    abandoned = 0
    errors = 0
    unmatched = 0
    rejections = collections.Counter()
    for line in lines:
        if line.startswith(('MATCH_START', 'MATCH_LOAD')):
            abandoned += len(pending)
            pending = []
        match = REQUEST.search(line)
        if match:
            unit, team, at, age, priority, trigger = match.groups()
            item = dict(unit=int(unit), team=int(team), at=float(at), scheduling_age=float(age), priority=float(priority), trigger=trigger)
            if pending and pending[0]['at'] != item['at']:
                abandoned += len(pending)
                pending = []
            pending.append(item)
            requests.append(item)
        match = REJECT.search(line)
        if match:
            rejections[match[4]] += 1
        match = RESPONSE.search(line)
        if match:
            if not pending:
                unmatched += 1
                continue
            accepted, seconds, inp, out, prefill, generation, total = match.groups()
            calls.append(dict(requested=len(pending), accepted=int(accepted), seconds=float(seconds), input_tokens=int(inp), output_tokens=int(out), prefill_seconds=float(prefill), generation_seconds=float(generation), units=[r['unit'] for r in pending], team=pending[0]['team'], at=pending[0]['at']))
            pending = []
        if line.startswith('OLLAMA_ERROR'):
            errors += 1
            abandoned += len(pending)
            pending = []
    timings = sorted(c['seconds'] for c in calls)
    requested = sum(c['requested'] for c in calls)
    accepted = sum(c['accepted'] for c in calls)
    return dict(completed_calls=len(calls), completed_requested_orders=requested,
                accepted_orders=accepted, acceptance_fraction=accepted/requested if requested else None,
                mean_call_seconds=statistics.mean(timings) if timings else None,
                median_call_seconds=statistics.median(timings) if timings else None,
                p95_call_seconds=timings[math.ceil(len(timings)*.95)-1] if timings else None,
                mean_prefill_seconds=statistics.mean(c['prefill_seconds'] for c in calls) if calls else None,
                mean_generation_seconds=statistics.mean(c['generation_seconds'] for c in calls) if calls else None,
                request_counts_by_team=dict(collections.Counter(r['team'] for r in requests)),
                triggers=dict(collections.Counter(r['trigger'] for r in requests)),
                rejection_reasons=dict(rejections), network_or_format_errors=errors,
                unfinished_requests=len(pending), abandoned_or_failed_requests=abandoned,
                unmatched_responses=unmatched,
                oldest_scheduling_age=sorted(requests,key=lambda r:r['scheduling_age'],reverse=True)[:8],
                limitations=['scheduling_age includes idle time since birth/load or last request; it is not continuous due-queue residence. Legacy sinceRequest logs also include pre-birth time.',
                             'Unfinished, failed or abandoned batches do not enter the completed acceptance denominator.',
                             'Choose a single match/load segment: older logs lack MATCH_LOAD boundaries and IDs may be reused.'], calls=calls)

if __name__ == '__main__':
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('log',type=pathlib.Path)
    parser.add_argument('--start-line',type=int,default=1)
    parser.add_argument('--output',type=pathlib.Path)
    args=parser.parse_args()
    if args.start_line<1: parser.error('--start-line must be positive')
    report=summarize(args.log.read_text().splitlines()[args.start_line-1:])
    text=json.dumps(report,indent=2)+'\n'
    if args.output: args.output.write_text(text)
    else: print(text,end='')

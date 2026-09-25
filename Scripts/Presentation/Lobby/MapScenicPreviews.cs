using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
namespace SignalFront;

// Authoring command: capture the same battle renderer used by a match, with the same map data and
// environment resources. The map picker loads these deterministic images rather than maintaining a
// second, prettier illustration of terrain that the player will never see in a match.
public partial class Main
{
    private static readonly string[] ScenicViews={"spawn","center","landmark"};
    private static string ScenicPath(int index,int view)
        =>$"res://Assets/Previews/map-{index:D2}-{ScenicViews[view]}.png";

}

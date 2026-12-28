using System.IO;
using UnrealBuildTool;

public class Raid : ModuleRules
{
	public Raid(ReadOnlyTargetRules Target) : base(Target)
	{
		PCHUsage = PCHUsageMode.UseExplicitOrSharedPCHs;
		// each file on its own, so what builds before a commit also builds after it
		bUseUnity = false;
		PublicDependencyModuleNames.AddRange(new[] { "Core", "CoreUObject", "Engine", "InputCore", "ProceduralMeshComponent" });
		PrivateDependencyModuleNames.AddRange(new[] { "AudioExtensions", "CascadeRuntime", "ChaosCloth", "ClothingSystemRuntimeCommon", "ClothingSystemRuntimeInterface", "ImageCore", "Niagara", "Projects", "RenderCore", "RHI", "RaidLoading", "Slate", "SlateCore", "VorbisAudioDecoder" });
		PrivateIncludePathModuleNames.Add("TargetPlatform"); // only for what the reader of music says about a file

		// The rules of the fight, built from C# by tools/rules.cmd
		string Rules = Path.Combine(ModuleDirectory, "..", "..", "ThirdParty", "RaidRules");
		PrivateIncludePaths.Add(Rules);
		RuntimeDependencies.Add(Path.Combine(Rules, "RaidRules.dll"));
		// letters, pictures and music, read as files
		RuntimeDependencies.Add("$(ProjectDir)/Interface/...");
	}
}

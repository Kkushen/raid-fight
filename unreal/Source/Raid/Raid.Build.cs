using System.IO;
using UnrealBuildTool;

public class Raid : ModuleRules
{
	public Raid(ReadOnlyTargetRules Target) : base(Target)
	{
		PCHUsage = PCHUsageMode.UseExplicitOrSharedPCHs;
		PublicDependencyModuleNames.AddRange(new[] { "Core", "CoreUObject", "Engine", "InputCore" });
		PrivateDependencyModuleNames.AddRange(new[] { "CascadeRuntime", "Projects", "RenderCore", "RHI", "Slate", "SlateCore" });

		// The rules of the fight, built from C# by rules.cmd
		string Rules = Path.Combine(ModuleDirectory, "..", "..", "ThirdParty", "RaidRules");
		PrivateIncludePaths.Add(Rules);
		RuntimeDependencies.Add(Path.Combine(Rules, "RaidRules.dll"));
	}
}

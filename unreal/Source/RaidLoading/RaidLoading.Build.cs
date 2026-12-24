using UnrealBuildTool;

/** Only the loading screen: it has to be there before the game itself. */
public class RaidLoading : ModuleRules
{
	public RaidLoading(ReadOnlyTargetRules Target) : base(Target)
	{
		PCHUsage = PCHUsageMode.UseExplicitOrSharedPCHs;
		bUseUnity = false;
		PublicDependencyModuleNames.Add("Core");
		PrivateDependencyModuleNames.AddRange(new[] { "CoreUObject", "Engine", "ImageCore", "MoviePlayer", "Slate", "SlateCore" });
	}
}

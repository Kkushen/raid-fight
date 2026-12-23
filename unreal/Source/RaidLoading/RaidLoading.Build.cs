using UnrealBuildTool;

/** Only the loading screen: it has to be there before the game itself. */
public class RaidLoading : ModuleRules
{
	public RaidLoading(ReadOnlyTargetRules Target) : base(Target)
	{
		PCHUsage = PCHUsageMode.UseExplicitOrSharedPCHs;
		bUseUnity = false;
		PrivateDependencyModuleNames.AddRange(new[] { "Core", "CoreUObject", "Engine", "MoviePlayer", "Slate", "SlateCore" });
	}
}

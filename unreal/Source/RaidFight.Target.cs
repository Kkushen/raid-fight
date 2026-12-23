using UnrealBuildTool;

public class RaidFightTarget : TargetRules
{
	public RaidFightTarget(TargetInfo Target) : base(Target)
	{
		Type = TargetType.Game;
		DefaultBuildSettings = BuildSettingsVersion.V8;
		IncludeOrderVersion = EngineIncludeOrderVersion.Unreal5_9;
		ExtraModuleNames.AddRange(new[] { "Raid", "RaidLoading" });
	}
}

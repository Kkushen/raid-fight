using UnrealBuildTool;

public class RaidFightEditorTarget : TargetRules
{
	public RaidFightEditorTarget(TargetInfo Target) : base(Target)
	{
		Type = TargetType.Editor;
		DefaultBuildSettings = BuildSettingsVersion.V8;
		IncludeOrderVersion = EngineIncludeOrderVersion.Unreal5_9;
		ExtraModuleNames.AddRange(new[] { "Raid", "RaidLoading" });
	}
}

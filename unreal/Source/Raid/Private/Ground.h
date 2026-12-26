#pragma once
#include "CoreMinimal.h"
enum class EAnswer : int32 { GetOut, GoIn, Share, CarryAway, None };
struct FGroundSign { const TCHAR* Id; const TCHAR* Name; const TCHAR* Line; EAnswer Answer; const TCHAR* Whose; FLinearColor Colour; };
const TArray<FGroundSign>& GroundSigns();

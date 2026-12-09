using RoR2;
using RoR2.Achievements;

namespace ShadowTheHedgehog.Modules.Achievements
{
    //automatically creates language tokens "ACHIEVMENT_{identifier.ToUpper()}_NAME" and "ACHIEVMENT_{identifier.ToUpper()}_DESCRIPTION" 
    // Shadow only: Sonic skin achievement, not registered
    // [RegisterAchievement(identifier, unlockableIdentifier, null, 10)]
    public class SonicMasteryAchievement : BaseMasteryUnlockable
    {
        public const string identifier = ShadowTheHedgehogPlugin.DEVELOPER_PREFIX + "SONICMASTERYUNLOCKABLE";
        public const string unlockableIdentifier = "Skins.ShadowTheHedgehog.Alt1";

        public override string RequiredCharacterBody => "ShadowTheHedgehog";

        //difficulty coeff 3 is monsoon. 3.5 is typhoon for grandmastery skins
        public override float RequiredDifficultyCoefficient => 3;
        
    }
}
using GameFoundation.Core;
using GameFoundation.Save;
using GameFoundation.HotUpdate;
using GameFoundation.Sdk;
using GameFoundation.UI;
using QFramework;

namespace ClutterHunt
{
    public sealed class ClutterHuntApp : Architecture<ClutterHuntApp>
    {
        /// <summary>
        /// Registers shared infrastructure before project-owned models and systems.
        /// </summary>
        protected override void Init()
        {
            FoundationCoreModule.Register(this);
            FoundationSaveModule.Register(this);
            FoundationHotUpdateModule.Register(this);
            FoundationSdkModule.Register(this);
            FoundationUiModule.Register(this);

            RegisterUtility<ISceneLoadingGateway>(new SceneLoadingGateway());
            RegisterUtility<ILevelPresentationProvider>(new ResourcesLevelPresentationProvider());

            RegisterModel(new LevelModel());
            RegisterModel(new ProgressModel());
            RegisterModel(new MenuModel());
            RegisterModel(new WalletModel());
            RegisterModel(new UserSettingsModel());
            RegisterSystem(new UserSettingsSystem());
            RegisterSystem(new WalletSystem());
            RegisterSystem(new ProgressSystem());
            RegisterSystem(new MenuNavigationSystem());
            RegisterSystem(new LevelSystem());
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            RegisterSystem(new DeveloperToolsSystem());
#endif
        }
    }
}

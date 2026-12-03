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
#if UNITY_EDITOR
        // Scene Reload stays enabled. Domain Reload may be skipped only with a fresh project session.
        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetEditorPlaySession()
        {
            if (mArchitecture != null)
                mArchitecture.GetSystem<MenuNavigationSystem>()?.EndEditorSession();
            mArchitecture = null;
            OnRegisterPatch = architecture => { };
        }
#endif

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

            RegisterUtility<IShopPurchaseStore>(new UnityShopPurchaseStore());
            RegisterUtility<ISceneLoadingGateway>(new SceneLoadingGateway());
            RegisterUtility<ILevelPresentationProvider>(new ResourcesLevelPresentationProvider());

            RegisterModel(new LevelModel());
            RegisterModel(new ProgressModel());
            RegisterModel(new MenuModel());
            RegisterModel(new ShopPurchaseModel());
            RegisterModel(new WalletModel());
            RegisterModel(new UserSettingsModel());
            RegisterSystem(new UserSettingsSystem());
            RegisterSystem(new WalletSystem());
            RegisterSystem(new ProgressSystem());
            RegisterSystem(new ShopPurchaseSystem());
            RegisterSystem(new MenuNavigationSystem());
            RegisterSystem(new LevelSystem());
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            RegisterSystem(new DeveloperToolsSystem());
#endif
        }
    }
}

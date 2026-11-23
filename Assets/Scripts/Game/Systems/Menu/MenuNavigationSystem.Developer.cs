#if UNITY_EDITOR || DEVELOPMENT_BUILD
namespace ClutterHunt
{
    public sealed partial class MenuNavigationSystem
    {
        internal bool CanDeveloperOpen(int level)
        {
            return !recovering&&request==null&&!menu.Loading.Value&&level>=0&&level<=LevelCatalog.Count&&
                gateway.CanLoad(level==0?"MainMenu":LevelCatalog.GameplayScene)&&(level==0||provider.Contains(level));
        }
        internal bool DeveloperOpen(int level)
        {
            if(!CanDeveloperOpen(level))return false;
            return Begin(level==0?"MainMenu":LevelCatalog.GameplayScene,level,false,false,MenuTab.Home,false);
        }
        internal void DeveloperCompletionNotice(string message)
        {
            if(request!=null&&request.Scene=="MainMenu")request.RecoveryNotice=message;
            else menu.Notice.Value=message;
        }
    }
}
#endif

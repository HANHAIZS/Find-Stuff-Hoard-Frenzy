#if UNITY_EDITOR || DEVELOPMENT_BUILD
using QFramework;
namespace ClutterHunt
{
    public enum DeveloperAction { Coins,Energy,Win,ResetSave,Restart,UnlockAll,PlayLevel }
    public sealed class SetDeveloperPanelOpenCommand:AbstractCommand<bool>
    {
        private readonly bool open;public SetDeveloperPanelOpenCommand(bool open){this.open=open;}
        protected override bool OnExecute(){var tools=this.GetSystem<DeveloperToolsSystem>();return tools.SetOpen(open);}
    }
    public sealed class DeveloperActionCommand:AbstractCommand<bool>
    {
        private readonly DeveloperAction action;private readonly int level;
        public DeveloperActionCommand(DeveloperAction action,int level=0){this.action=action;this.level=level;}
        protected override bool OnExecute(){var tools=this.GetSystem<DeveloperToolsSystem>();return tools.Execute(action,level);}
    }
    public sealed class ConfirmDeveloperResetCommand:AbstractCommand<bool>
    {
        private readonly bool confirm;public ConfirmDeveloperResetCommand(bool confirm){this.confirm=confirm;}
        protected override bool OnExecute(){var tools=this.GetSystem<DeveloperToolsSystem>();return tools.ConfirmReset(confirm);}
    }
}
#endif

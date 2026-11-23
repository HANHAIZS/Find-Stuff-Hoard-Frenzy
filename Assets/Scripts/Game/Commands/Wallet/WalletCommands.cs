using QFramework;
namespace ClutterHunt
{
    public sealed class AddWalletBalanceCommand : AbstractCommand
    {
        private readonly WalletCurrency currency;
        public AddWalletBalanceCommand(WalletCurrency currency){this.currency=currency;}
        protected override void OnExecute(){var wallet=this.GetSystem<WalletSystem>();wallet.Add(currency);}
    }
    public sealed class RefreshWalletCommand : AbstractCommand
    {
        protected override void OnExecute(){var wallet=this.GetSystem<WalletSystem>();wallet.Refresh();}
    }
    public sealed class PersistWalletCommand : AbstractCommand
    {
        protected override void OnExecute(){var wallet=this.GetSystem<WalletSystem>();wallet.Persist();}
    }
    public sealed class SpendEnergyCommand : AbstractCommand<bool>
    {
        protected override bool OnExecute(){var wallet=this.GetSystem<WalletSystem>();return wallet.TrySpendEnergy();}
    }
}

using QFramework;
namespace ClutterHunt
{
    public sealed class ShopPurchaseModel:AbstractModel
    {
        public readonly BindableProperty<bool> Busy=new BindableProperty<bool>(false);
        public readonly BindableProperty<string> Failure=new BindableProperty<string>(null);
        public readonly BindableProperty<int> ProductRevision=new BindableProperty<int>(0);
        protected override void OnInit() { }
    }
}

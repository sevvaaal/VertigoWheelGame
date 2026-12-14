using System;
using System.Collections.Generic;
using NUnit.Framework;
using Vertigo.Core;
using Vertigo.Data;
using Vertigo.Economy;

namespace Vertigo.Tests.EditMode
{
    public class WalletTests
    {
        #region Fields

        private TestAssets _assets;
        private EventBus _eventBus;
        private Wallet _wallet;
        private RewardCategorySO _currency;
        private RewardCategorySO _item;
        private RewardTypeSO _cash;
        private RewardTypeSO _gold;
        private RewardTypeSO _rifle;
        private WalletChangedEvent _lastChange;

        #endregion

        #region Setup

        [SetUp]
        public void CreateWallet()
        {
            _assets = new TestAssets();
            _eventBus = new EventBus();
            _eventBus.Subscribe<WalletChangedEvent>(HandleWalletChanged);
            _wallet = new Wallet(_eventBus);
            _currency = _assets.CreateRewardCategory();
            _item = _assets.CreateRewardCategory();
            _cash = _assets.CreateRewardType(_currency);
            _gold = _assets.CreateRewardType(_currency);
            _rifle = _assets.CreateRewardType(_item);
        }

        [TearDown]
        public void Cleanup()
        {
            _eventBus.Unsubscribe<WalletChangedEvent>(HandleWalletChanged);
            _assets.DestroyAll();
        }

        #endregion

        #region Tests

        [Test]
        public void Deposit_KeepsEachCategoryApart()
        {
            _wallet.Deposit(Run((_cash, 300), (_rifle, 1)));

            CollectionAssert.AreEquivalent(Run((_cash, 300)), _wallet.GetAmounts(_currency));
            CollectionAssert.AreEquivalent(Run((_rifle, 1)), _wallet.GetAmounts(_item));
        }

        [Test]
        public void Deposit_HoldsSeveralCurrencies()
        {
            _wallet.Deposit(Run((_cash, 300), (_gold, 20)));

            Assert.AreEqual(300, _wallet.GetAmount(_cash));
            Assert.AreEqual(20, _wallet.GetAmount(_gold));
        }

        [Test]
        public void Deposit_AddsUpAcrossRuns()
        {
            _wallet.Deposit(Run((_cash, 300)));
            _wallet.Deposit(Run((_cash, 200)));

            Assert.AreEqual(500, _wallet.GetAmount(_cash));
        }

        [Test]
        public void Deposit_PublishesNewTotal()
        {
            _wallet.Deposit(Run((_cash, 300)));
            _wallet.Deposit(Run((_cash, 200)));

            Assert.AreEqual(_cash, _lastChange.Type);
            Assert.AreEqual(500, _lastChange.Total);
        }

        [Test]
        public void NewWallet_HoldsNothing()
        {
            Assert.AreEqual(0, _wallet.GetAmount(_cash));
            CollectionAssert.IsEmpty(_wallet.GetAmounts(_currency));
        }

        [Test]
        public void Deposit_RewardTypeWithoutCategory_Throws()
        {
            Assert.Throws<ArgumentException>(DepositUncategorizedReward);
        }

        #endregion

        #region Helpers

        private static Dictionary<RewardTypeSO, int> Run(params (RewardTypeSO Type, int Amount)[] rewards)
        {
            Dictionary<RewardTypeSO, int> run = new Dictionary<RewardTypeSO, int>();
            foreach ((RewardTypeSO type, int amount) in rewards)
            {
                run[type] = amount;
            }

            return run;
        }

        private void HandleWalletChanged(WalletChangedEvent walletChanged)
        {
            _lastChange = walletChanged;
        }

        private void DepositUncategorizedReward()
        {
            _wallet.Deposit(Run((_assets.CreateRewardType(null), 1)));
        }

        #endregion
    }
}

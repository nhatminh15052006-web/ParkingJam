using System;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class ParkingJam
{
    private const string ProgressKey = "ClearTheLot.Progress.v1";

    private readonly struct ShopOffer
    {
        public readonly string Title, Price, Note;
        public readonly ToyIcon Icon;
        public readonly bool Bundle;
        public readonly int CoinCost, HintCount;

        private const int CoinsPerHint = 100;

        public ShopOffer(int hints)
            : this(hints + " lượt gợi ý", (hints * CoinsPerHint).ToString("N0",
                System.Globalization.CultureInfo.GetCultureInfo("vi-VN")) + " xu", ToyIcon.Hint, bundle: hints > 3)
        {
            HintCount = hints;
            CoinCost = hints * CoinsPerHint;
        }

        public ShopOffer(string title, string price, ToyIcon icon, bool bundle = false, string note = null)
        {
            Title = title;
            Price = price;
            Icon = icon;
            Bundle = bundle;
            Note = note;
            HintCount = 0;
            CoinCost = 0;
        }
    }

    private static readonly ShopOffer[] ItemOffers =
    {
        new ShopOffer(hints: 1),
        new ShopOffer(hints: 3),
        new ShopOffer(hints: 10),
        new ShopOffer(hints: 30)
    };

    private static readonly ShopOffer[] CoinOffers =
    {
        new ShopOffer("200 xu", "22.000 đ", ToyIcon.Coin),
        new ShopOffer("600 xu", "59.000 đ", ToyIcon.Coin, bundle: true),
        new ShopOffer("1.400 xu", "129.000 đ", ToyIcon.Coin, bundle: true),
        new ShopOffer("3.200 xu", "249.000 đ", ToyIcon.Coin, bundle: true),
        new ShopOffer("Gỡ quảng cáo xen kẽ", "89.000 đ", ToyIcon.NoAds, note: "Mua một lần")
    };

    private enum PurchaseDialog { None, Confirm, Success }
    private PurchaseDialog purchaseDialog;
    private ShopOffer purchaseOffer;

    private ShopOffer[] CurrentShopOffers => coinShopTab ? CoinOffers : ItemOffers;

    private void SelectShopOffer(ShopOffer offer)
    {
        shopMessage = string.Empty;
        if (offer.HintCount == 0 || !CheckPurchaseFunds(offer))
            return;

        purchaseOffer = offer;
        purchaseDialog = PurchaseDialog.Confirm;
    }

    private bool CheckPurchaseFunds(ShopOffer offer)
    {
        if (totalCoins >= offer.CoinCost)
            return true;

        shopMessage = "Bạn cần thêm " + (offer.CoinCost - totalCoins) + " xu.";
        return false;
    }

    private void HandlePurchaseDialogAction(string action)
    {
        if (action == "shop:back" ||
            (purchaseDialog == PurchaseDialog.Confirm && action == "shop:cancel") ||
            (purchaseDialog == PurchaseDialog.Success && action == "shop:done"))
        {
            purchaseDialog = PurchaseDialog.None;
            return;
        }

        if (purchaseDialog != PurchaseDialog.Confirm || action != "shop:confirm")
            return;

        if (!CheckPurchaseFunds(purchaseOffer))
        {
            purchaseDialog = PurchaseDialog.None;
            return;
        }

        totalCoins -= purchaseOffer.CoinCost;
        hintUses += purchaseOffer.HintCount;
        SaveProgress();
        purchaseDialog = PurchaseDialog.Success;
        if (purchaseSound != null)
            purchaseSound.Play();
    }

    private readonly HashSet<string> redeemedCoinPacks = new HashSet<string>();
    private string shopMessage = string.Empty;

    [Serializable]
    private sealed class SavedProgress
    {
        public int coins;
        public int hints;
        public bool levelThreeGiftClaimed, hintIntroPending;
        public int[] bestStars;
        public List<string> redeemedCoinPacks;
    }

    private void LoadProgress()
    {
        string savedJson = PlayerPrefs.GetString(ProgressKey, string.Empty);
        if (string.IsNullOrWhiteSpace(savedJson))
        {
            return;
        }

        SavedProgress progress;
        try
        {
            progress = JsonUtility.FromJson<SavedProgress>(savedJson);
        }
        catch (ArgumentException)
        {
            Debug.LogWarning("Không đọc được dữ liệu tiến trình Clear The Lot.");
            return;
        }

        if (progress == null)
        {
            return;
        }

        totalCoins = Mathf.Max(0, progress.coins);
        hintUses = Mathf.Max(0, progress.hints);
        levelThreeGiftClaimed = progress.levelThreeGiftClaimed;
        hintIntroPending = progress.hintIntroPending;
        redeemedCoinPacks.Clear();
        if (progress.redeemedCoinPacks != null)
        {
            redeemedCoinPacks.UnionWith(progress.redeemedCoinPacks);
        }

        highestUnlockedLevel = 1;
        bestStarsByLevel.Clear();
        claimedLevelRewards.Clear();
        if (progress.bestStars != null)
        {
            int savedLevelCount = Mathf.Min(LevelCount, progress.bestStars.Length);
            for (int i = 0; i < savedLevelCount; i++)
            {
                int stars = Mathf.Clamp(progress.bestStars[i], 0, 3);
                if (stars == 0)
                {
                    continue;
                }

                int levelNumber = i + 1;
                bestStarsByLevel[levelNumber] = stars;
                claimedLevelRewards.Add(levelNumber);
                highestUnlockedLevel = Mathf.Min(LevelCount, levelNumber + 1);
            }
        }

        selectedLevelId = highestUnlockedLevel;
    }

    private void SaveProgress()
    {
        if (!Application.isPlaying)
        {
            return;
        }

        SavedProgress progress = new SavedProgress
        {
            coins = totalCoins,
            hints = hintUses,
            levelThreeGiftClaimed = levelThreeGiftClaimed,
            hintIntroPending = hintIntroPending,
            bestStars = new int[LevelCount],
            redeemedCoinPacks = new List<string>(redeemedCoinPacks)
        };
        for (int i = 0; i < progress.bestStars.Length; i++)
        {
            progress.bestStars[i] = GetBestStars(i + 1);
        }

        PlayerPrefs.SetString(ProgressKey, JsonUtility.ToJson(progress));
        PlayerPrefs.Save();
    }
}

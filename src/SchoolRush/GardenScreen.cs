using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using SchoolRush.Core;

namespace SchoolRush;

/// <summary>The Seed &amp; Produce Crate and the basket, and the garden's own controls along the bottom of the screen.</summary>
public sealed class GardenScreen(UiSkin skin, ContentBank art)
{
    private const int IconScale = 2;

    private static readonly CampusUpgradeKind[] Buildable = [CampusUpgradeKind.GardenBeds, CampusUpgradeKind.AnimalPen];

    private sealed record Deal(string Label, bool Enabled, GardenRequest Request);

    /// <summary>One card in a window: what it is, and one or two things to do with it.</summary>
    private sealed record Offer(Rectangle Icon, string Title, string About, string Detail, Deal? First, Deal? Second);

    private static List<Offer> OffersIn(GameState state, PlayerActivitySession session)
    {
        if (session.Kind == ActivityKind.Basket) return Basket(state);
        return session.CrateTab switch
        {
            CrateTab.Buy => Seeds(state),
            CrateTab.Sell => Produce(state),
            CrateTab.Improve => [],
            _ => throw new ArgumentOutOfRangeException(nameof(session), session.CrateTab, null)
        };
    }

    private static List<Offer> Seeds(GameState state)
    {
        const int several = 5;
        var offers = GardenShop.Packets.Select(packet =>
        {
            var crop = GardenSystem.Spec(packet.Crop);
            var again = crop.RegrowDays is { } days ? $", then {days}" : "";
            return new Offer(CropArt.Packet(packet.Crop), crop.Label, packet.About, $"{crop.Days} watered days{again}. Have {GardenShop.CountOf(state, crop.SeedItemId)}.",
                new($"Buy ${packet.Price}", state.Money >= packet.Price, new() { Action = GardenAction.BuySeeds, Crop = packet.Crop }),
                new($"x{several} ${packet.Price * several}", state.Money >= packet.Price * several, new() { Action = GardenAction.BuySeeds, Crop = packet.Crop, Quantity = several }));
        }).ToList();
        offers.Add(new Offer(CropArt.Hay, "Hay Bale", "One fills the trough and feeds everyone for a day.", $"Have {state.Animals.HayBales} of {GardenShop.MostHay}.",
            Hay(1), Hay(several)));
        return offers;

        Deal Hay(int bales) => new(bales == 1 ? $"Buy ${GardenShop.HayPrice}" : $"x{bales} ${GardenShop.HayPrice * bales}",
            state.Money >= GardenShop.HayPrice * bales && state.Animals.HayBales + bales <= GardenShop.MostHay,
            new() { Action = GardenAction.BuyHay, Quantity = bales });
    }

    private static List<Offer> Produce(GameState state) =>
    [
        .. from good in GardenShop.Goods
        let count = GardenShop.CountOf(state, good.ItemId)
        where count > 0
        select new Offer(CropArt.Good(good.ItemId), good.Label, good.About, $"Have {count}. The kitchen pays ${good.Price} each.",
            new($"Sell ${good.Price}", true, new() { Action = GardenAction.Sell, ItemId = good.ItemId }),
            count == 1 ? null : new($"All ${good.Price * count}", true, new() { Action = GardenAction.Sell, ItemId = good.ItemId, Quantity = count }))
    ];

    private static List<Offer> Basket(GameState state)
    {
        var near = GardenShop.Nearby(state, state.LocalPlayer);
        return
        [
            .. from good in GardenShop.Goods
            let count = GardenShop.CountOf(state, good.ItemId)
            where count > 0
            select new Offer(CropArt.Good(good.ItemId), good.Label, good.About, $"Have {count}. {good.Use?.Effects ?? "Give it away or sell it."}",
                good.Use == null ? null : new(good.Use.Verb, true, new() { Action = GardenAction.Eat, ItemId = good.ItemId }),
                near == null ? null : new("Give", SchoolLifeSystems.CanGiveGift(state, state.LocalPlayerId, near.Id), new() { Action = GardenAction.Give, ItemId = good.ItemId, To = near.Id }))
        ];
    }

    /// <param name="send">Asks for something, wherever the game decides it.</param>
    public void Update(GameState state, PlayerActivitySession session, KeyboardState keys, KeyboardState prevKeys, bool clicked, Point mouse, Action<NetMessage> send)
    {
        var isCrate = session.Kind == ActivityKind.SeedCrate;
        if (Pressed(Keys.Escape) || clicked && GardenLayout.Close.Contains(mouse.X, mouse.Y) || !isCrate && Pressed(Keys.F))
        {
            Ask(new GardenRequest { Action = GardenAction.CloseWindow });
            return;
        }
        if (isCrate)
        {
            foreach (var tab in Enum.GetValues<CrateTab>())
            {
                if (!Pressed(Keys.D1 + (int)tab) && !(clicked && GardenLayout.Tab(tab).Contains(mouse.X, mouse.Y))) continue;
                (session.CrateTab, session.SelectedIndex) = (tab, 0);
                return;
            }
        }

        var isBuilding = isCrate && session.CrateTab == CrateTab.Improve;
        var offers = OffersIn(state, session);
        var (count, across) = isBuilding ? (Buildable.Length, Buildable.Length) : (offers.Count, GardenLayout.CardsAcross);
        if (count == 0) return;
        session.SelectedIndex = Math.Clamp(session.SelectedIndex, 0, count - 1);
        Choose(Keys.Left, Keys.A, -1);
        Choose(Keys.Right, Keys.D, 1);
        Choose(Keys.Up, Keys.W, -across);
        Choose(Keys.Down, Keys.S, across);
        var go = Pressed(Keys.Space) || Pressed(Keys.Enter);

        if (isBuilding)
        {
            for (var i = 0; i < count; i++)
            {
                if ((!go || i != session.SelectedIndex) && !(clicked && GardenLayout.ImproveButton(GardenLayout.ImproveCard(i)).Contains(mouse.X, mouse.Y))) continue;
                if (CanBuild(state, Buildable[i])) send(new NetMessage { Type = NetMessage.CampusType, Campus = new CampusRequest { Upgrade = Buildable[i] } });
                return;
            }
            return;
        }

        for (var i = 0; i < count; i++)
        {
            var card = GardenLayout.Card(i);
            var isChosen = i == session.SelectedIndex;
            if (offers[i].First is { Enabled: true } first && (isChosen && go || clicked && GardenLayout.CardButton(card, second: false).Contains(mouse.X, mouse.Y))) Ask(first.Request);
            else if (offers[i].Second is { Enabled: true } second && (isChosen && Pressed(Keys.E) || clicked && GardenLayout.CardButton(card, second: true).Contains(mouse.X, mouse.Y))) Ask(second.Request);
            else continue;
            session.SelectedIndex = i;
            return;
        }

        bool Pressed(Keys key) => keys.IsKeyDown(key) && prevKeys.IsKeyUp(key);

        void Choose(Keys arrow, Keys letter, int by)
        {
            if ((Pressed(arrow) || Pressed(letter)) && session.SelectedIndex + by >= 0 && session.SelectedIndex + by < count) session.SelectedIndex += by;
        }

        void Ask(GardenRequest request) => send(new NetMessage { Type = NetMessage.GardenType, Garden = request });
    }

    private static bool CanBuild(GameState state, CampusUpgradeKind kind) =>
        CampusUpgrades.Next(state, kind) is { } next && CampusUpgrades.PriceOf(state, next) is { } price && state.Money >= price;

    public void Draw(GameState state, PlayerActivitySession session, int mouseX, int mouseY)
    {
        var isCrate = session.Kind == ActivityKind.SeedCrate;
        var window = GardenLayout.Window;
        skin.Dim(0.5f);
        skin.Window(window);
        Icon(isCrate ? CropArt.Packet(CropKind.SweetRadish) : CropArt.Good("sun_berry"), window.X + 28, window.Y + 18);
        skin.HudText(isCrate ? "Seed & Produce Crate" : "Garden Basket", window.X + 104, window.Y + 24, 2, UiSkin.Ink);
        skin.HudText(isCrate ? $"Money ${state.Money}. The kitchen buys whatever you grow, and Ms. Mercer keeps the books." : NearbyLine(state), window.X + 104, window.Y + 58, 1, UiSkin.WoodDark);

        if (isCrate)
        {
            foreach (var tab in Enum.GetValues<CrateTab>())
            {
                var area = GardenLayout.Tab(tab);
                skin.Button(area, $"[{(int)tab + 1}] {TabName(tab)}", session.CrateTab == tab, area.Contains(mouseX, mouseY), false);
            }
        }
        skin.ParchmentPanel(GardenLayout.List);

        if (isCrate && session.CrateTab == CrateTab.Improve)
        {
            for (var i = 0; i < Buildable.Length; i++) DrawImprovement(state, Buildable[i], GardenLayout.ImproveCard(i), i == session.SelectedIndex, mouseX, mouseY);
        }
        else
        {
            var offers = OffersIn(state, session);
            for (var i = 0; i < offers.Count; i++) DrawOffer(offers[i], GardenLayout.Card(i), i == Math.Clamp(session.SelectedIndex, 0, offers.Count - 1), mouseX, mouseY);
            if (offers.Count == 0)
                skin.HudText("Nothing here yet. Pick something in the garden, or look in the baskets by the coop and the hutch.", GardenLayout.List.X + 24, GardenLayout.List.Y + 24, 1, UiSkin.Ink);
        }

        skin.Button(GardenLayout.Close, "Close", false, GardenLayout.Close.Contains(mouseX, mouseY), false);
        skin.HudText(Help(session, isCrate), window.X + 28, window.Bottom - 46, 1, UiSkin.Ink);
    }

    private static string Help(PlayerActivitySession session, bool isCrate) =>
        !isCrate ? "Arrows choose  |  Space use it  |  E give it  |  Esc close"
        : session.CrateTab == CrateTab.Improve ? "Arrows choose  |  Space build it  |  1-3 change tab  |  Esc close"
        : session.CrateTab == CrateTab.Sell ? "Arrows choose  |  Space sell one  |  E sell all  |  1-3 change tab  |  Esc close"
        : "Arrows choose  |  Space buy one  |  E buy five  |  1-3 change tab  |  Esc close";

    private static string TabName(CrateTab tab) => tab switch
    {
        CrateTab.Buy => "Seeds & Feed",
        CrateTab.Sell => "Sell Produce",
        CrateTab.Improve => "Build",
        _ => throw new ArgumentOutOfRangeException(nameof(tab), tab, null)
    };

    private static string NearbyLine(GameState state)
    {
        if (GardenShop.Nearby(state, state.LocalPlayer) is not { } npc) return "Eat something, brew something, or carry it to somebody who would like it.";
        var name = SceneCast.KnownAs(state, npc).Name;
        var courted = RomanceSystem.IsCandidate(npc.Id);
        return SchoolLifeSystems.CanGiveGift(state, state.LocalPlayerId, npc.Id)
            ? $"{name} is right here. {(courted ? $"One gift a day and {RomanceSystem.GiftsPerWeek} a week" : "One gift a day")}, so choose well."
            : courted && !RomanceSystem.GaveGiftToday(state, state.LocalPlayerId, npc.Id)
                ? $"{name} is right here, and has had {RomanceSystem.GiftsPerWeek} gifts this week. Monday is a new week."
                : $"{name} is right here, and has already had a gift today.";
    }

    private void DrawOffer(Offer offer, UiRect card, bool isChosen, int mouseX, int mouseY)
    {
        const int textLeft = 86, textChars = 35;
        skin.TooltipCard(card, isChosen);
        Icon(offer.Icon, card.X + 12, card.Y + 12);
        skin.HudText(offer.Title, card.X + textLeft, card.Y + 10, 2, UiSkin.Ink);
        skin.Wrapped(offer.About, card.X + textLeft, card.Y + 36, 1, UiSkin.WoodDark, textChars);
        skin.HudText(offer.Detail, card.X + textLeft, card.Y + 75, 1, UiSkin.Confirm);
        foreach (var (deal, second) in new[] { (offer.First, false), (offer.Second, true) })
        {
            if (deal == null) continue;
            var button = GardenLayout.CardButton(card, second);
            skin.Button(button, deal.Label, deal.Enabled && !second, deal.Enabled && button.Contains(mouseX, mouseY), false);
            if (!deal.Enabled) skin.Fill(button, UiSkin.Parchment * 0.55f);
        }
    }

    private void DrawImprovement(GameState state, CampusUpgradeKind kind, UiRect card, bool isChosen, int mouseX, int mouseY)
    {
        var isBeds = kind == CampusUpgradeKind.GardenBeds;
        var tier = CampusUpgrades.TierOf(state, kind);
        var next = CampusUpgrades.Next(state, kind);
        skin.TooltipCard(card, isChosen);
        skin.HudText(isBeds ? "Garden Beds" : "Animal Pen", card.X + 16, card.Y + 14, 2, UiSkin.Ink);
        skin.HudText($"Tier {tier} of {CampusUpgrades.TopTier(kind)}", card.Right - 16 - UiSkin.TextWidth("Tier 1 of 3", 1), card.Y + 20, 1, UiSkin.Confirm);

        // What it will look like, on a patch of the same grass.
        var scene = new UiRect(card.X + 16, card.Y + 46, card.W - 32, 214);
        skin.Fill(scene, new Color(122, 152, 84));
        skin.Stroke(scene, UiSkin.WoodDark);
        var pictures = (isBeds, next?.Tier ?? tier) switch
        {
            (true, 2) => new[] { ("bed", 2), ("brass_pump", 2) },
            (true, _) => [("greenhouse_front", 1), ("drip_manifold", 2)],
            (false, 2) => [("painted_coop", 2), ("painted_hutch", 2)],
            (false, _) => [("pavilion", 1), ("auto_feeder", 2)]
        };
        var width = pictures.Sum(p => GardenArt.Cells[p.Item1].W * p.Item2) + 28;
        var x = scene.CenterX - width / 2;
        foreach (var (cell, scale) in pictures)
        {
            var picture = GardenArt.Cells[cell];
            // The greenhouse is taller than the frame, so its roof runs out of the top.
            var cut = Math.Max(0, picture.H - (scene.H - 14) / scale);
            skin.Image(art.Garden, new Rectangle(picture.X, picture.Y + cut, picture.W, picture.H - cut), x, scene.Bottom - 8 - (picture.H - cut) * scale, scale);
            x += picture.W * scale + 28;
        }

        skin.HudText(next?.Label ?? "As good as it gets", card.X + 16, scene.Bottom + 12, 2, UiSkin.WoodDark);
        skin.Wrapped(About(kind, next?.Tier), card.X + 16, scene.Bottom + 38, 1, UiSkin.Ink, 58);
        if (next == null || CampusUpgrades.PriceOf(state, next) is not { } price) return;
        var button = GardenLayout.ImproveButton(card);
        var canBuild = CanBuild(state, kind);
        skin.Button(button, $"Build it, ${price}", canBuild, canBuild && button.Contains(mouseX, mouseY), false);
        if (!canBuild) skin.HudText($"${price - state.Money} short. Sell some produce first.", button.Right + 14, button.Y + 12, 1, UiSkin.AlertRed);
    }

    private static string About(CampusUpgradeKind kind, int? tier) => (kind, tier) switch
    {
        (CampusUpgradeKind.GardenBeds, 2) => "Six more squares in the north-west, and a pump strong enough to water a whole row with one pour.",
        (CampusUpgradeKind.GardenBeds, 3) => "Glass over the third bed, where everything is ready a day sooner, and drip hoses that water every bed at dawn.",
        (CampusUpgradeKind.AnimalPen, 2) => "Barn-red paint and fresh trim, a patch of clover, and room for two more: Button the hen and Biscuit the bunny.",
        (CampusUpgradeKind.AnimalPen, 3) => "A proper pavilion with a weathervane, and a hopper that fills the trough every morning before anyone is up.",
        _ => "There is nothing left to build here. Pull up a bench and enjoy it."
    };

    /// <summary>The seed packets, the can and the basket, for as long as the player is in the garden.</summary>
    /// <returns>Whether the seed packets are up, so the usual bar has to go.</returns>
    public bool DrawControls(GameState state, InteractablePrompt? prompt, int mouseX, int mouseY)
    {
        var player = state.LocalPlayer;
        var inGarden = player.Zone == ZoneId.SchoolGarden;
        var carried = GardenShop.Goods.Sum(g => GardenShop.CountOf(state, g.ItemId));
        if (inGarden || carried > 0 && prompt?.NpcId != null)
        {
            var pill = GardenLayout.BasketPill;
            skin.TooltipCard(pill, pill.Contains(mouseX, mouseY));
            skin.Image(art.Garden, SourceOf("egg_basket"), pill.X + 10, pill.Y + 8, 1);
            skin.HudText($"[F] Basket {carried}", pill.X + 44, pill.Y + 13, 1, UiSkin.Ink);
        }
        if (!inGarden) return false;

        if (CampusUpgrades.TierOf(state, CampusUpgradeKind.GardenBeds) < GardenSystem.DripTier)
        {
            var pill = GardenLayout.CanPill;
            skin.TooltipCard(pill, false);
            skin.Image(art.Crops, CropArt.WateringCan, pill.X + 8, pill.Y + 1, 1);
            var water = state.Garden.WateringCan;
            skin.HudText($"{water}/{GardenSystem.FullCan}", pill.X + 50, pill.Y + 8, 1, water == 0 ? UiSkin.AlertRed : UiSkin.Ink);
            skin.ColorBar(pill.X + 50, pill.Y + 24, 62, 8, water / (float)GardenSystem.FullCan, new Color(92, 164, 206));
        }

        if (!ShowsSeeds(state, prompt)) return false;
        var bar = GardenLayout.SeedBar;
        var inHand = GardenSystem.SeedInHand(state, player);
        skin.Window(bar);
        for (var i = 0; i < GardenSystem.Crops.Count; i++)
        {
            var crop = GardenSystem.Crops[i];
            var slot = HudLayout.HotbarSlotAt(bar, i);
            var count = GardenShop.CountOf(state, crop.SeedItemId);
            skin.HotbarSlot(slot, $"{i + 1}", crop.Kind == inHand, slot.Contains(mouseX, mouseY));
            skin.Image(art.Crops, CropArt.Packet(crop.Kind), slot.X + 12, slot.Y + 6, 1, count > 0 ? null : Color.White * 0.3f);
            var label = $"x{count}";
            var x = slot.Right - 5 - UiSkin.TextWidth(label, 1);
            skin.Fill(x - 2, slot.Bottom - 19, UiSkin.TextWidth(label, 1) + 4, 15, UiSkin.Ink * 0.82f);
            skin.HudText(label, x, slot.Bottom - 18, 1, count > 0 ? UiSkin.Cream : UiSkin.Cream * 0.6f);
        }
        return true;
    }

    /// <summary>The packet a click lands on, by its place in the bar, or -1.</summary>
    public static int SeedAt(GameState state, InteractablePrompt? prompt, int x, int y)
    {
        if (!ShowsSeeds(state, prompt)) return -1;
        return Enumerable.Range(0, GardenSystem.Crops.Count).Where(i => HudLayout.HotbarSlotAt(GardenLayout.SeedBar, i).Contains(x, y)).FirstOrDefault(-1);
    }

    public static bool IsFromGarden(string itemId) => GardenShop.Good(itemId) != null || GardenSystem.Crops.Any(c => c.SeedItemId == itemId);

    /// <summary>Lines up everything from the garden along the bottom of the bag page.</summary>
    /// <returns>Where the pictures start, which is where anything above them has to stop.</returns>
    public int DrawBag(GameState state, UiRect page)
    {
        const int across = 7, stepX = 60, stepY = 42;
        var pictures = GardenSystem.Crops.Select(c => (Icon: CropArt.Packet(c.Kind), Count: GardenShop.CountOf(state, c.SeedItemId)))
            .Concat(GardenShop.Goods.Select(g => (Icon: CropArt.Good(g.ItemId), Count: GardenShop.CountOf(state, g.ItemId))))
            .Where(p => p.Count > 0).ToList();
        if (pictures.Count == 0) return page.Bottom - 8;
        var top = page.Bottom - 8 - (pictures.Count + across - 1) / across * stepY;
        skin.HudText("From the garden", page.X + 12, top - 18, 1, UiSkin.WoodDark);
        for (var i = 0; i < pictures.Count; i++)
        {
            var (x, y) = (page.X + 12 + i % across * stepX, top + i / across * stepY);
            skin.Image(art.Crops, pictures[i].Icon, x, y, 1);
            skin.HudText($"{pictures[i].Count}", x + 34, y + 18, 1, UiSkin.Ink);
        }
        return top - 24;
    }

    private static bool ShowsSeeds(GameState state, InteractablePrompt? prompt) => prompt?.Plot is { } plot && state.Garden.Plots[plot].Crop == null;

    private void Icon(Rectangle source, int x, int y) => skin.Image(art.Crops, source, x, y, IconScale);

    private static Rectangle SourceOf(string cell)
    {
        var picture = GardenArt.Cells[cell];
        return new(picture.X, picture.Y, picture.W, picture.H);
    }
}

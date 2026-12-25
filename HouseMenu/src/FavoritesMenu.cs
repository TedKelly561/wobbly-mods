using System;
using System.IO;
using UnityEngine;
using WobblyMods.Core;
using WobblyMods.HouseMenu.Icons;

namespace WobblyMods.HouseMenu
{
    /// <summary>
    /// The Favorites page: each player stars the pieces they use most, and finds them again in one place.
    /// Tiles on the page place the piece (same as its normal tile). "Star what I'm looking at" stars the piece
    /// the player is looking at (or last placed); "Un-star it" takes the star off. The list is saved per player
    /// (Core.Favorites) in the saves folder, so it is still there next time. Built but not yet run in the game.
    /// </summary>
    internal sealed class FavoritesMenu
    {
        private const string Kind = "WobblyFavorites";

        private readonly PlayerSession _session;
        private readonly Action<CatalogItem> _place;
        private readonly Favorites _favorites;
        private readonly MenuTab _tab;

        private FavoritesMenu(PlayerSession session, Action<CatalogItem> place)
        {
            _session = session;
            _place = place;
            _favorites = Load(session.PlayerIndex);
            var page = new MenuPage("Favorites");
            _tab = page.MainTab().AsGrid();
            Page = page;
            Rebuild();
        }

        public MenuPage Page { get; private set; }

        /// <summary>Makes the Favorites page for a player. <paramref name="place"/> is what a normal tile does when picked.</summary>
        public static MenuPage Create(PlayerSession session, Action<CatalogItem> place)
        {
            return new FavoritesMenu(session, place).Page;
        }

        private int Player
        {
            get { return _session.PlayerIndex; }
        }

        private void Rebuild()
        {
            _tab.Items.Clear();
            _tab.Add("Star what I'm looking at", () => StarTarget(true)).Icon = SymbolIcons.Key("star");
            _tab.Add("Un-star it", () => StarTarget(false)).Icon = SymbolIcons.Key("minus");
            foreach (string id in _favorites.Ids)
            {
                CatalogItem item = FurnitureCatalog.Find(id);
                if (item == null || HiddenItems.IsHidden(id)) continue;
                CatalogItem captured = item;
                _tab.Add(item.DisplayName, () => _place(captured)).Icon = item.Symbol != null ? SymbolIcons.Key(item.Symbol) : item.Id;
            }
        }

        private void StarTarget(bool star)
        {
            // What she is looking at, or if that isn't a menu piece, the last thing she placed.
            CatalogItem item = ItemOf(GameBindings.FindEditableInView(Player)) ?? ItemOf(GameBindings.LastSpawnedBy(Player));
            if (item == null)
            {
                _session.Status = "Look at something you placed from the menu, then pick this.";
                return;
            }
            if (star)
            {
                if (HiddenItems.IsHidden(item.Id)) { _session.Status = item.DisplayName + " isn't available right now."; return; }
                if (_favorites.Contains(item.Id)) { _session.Status = item.DisplayName + " is already a favorite."; return; }
                if (!_favorites.Add(item.Id)) { _session.Status = "Favorites are full. Un-star one first."; return; }
                _session.Status = "Starred " + item.DisplayName + ".";
            }
            else
            {
                if (!_favorites.Remove(item.Id)) { _session.Status = item.DisplayName + " wasn't a favorite."; return; }
                _session.Status = "Un-starred " + item.DisplayName + ".";
            }
            Save(star);
            Rebuild();
        }

        private static CatalogItem ItemOf(GameObject target)
        {
            return target == null ? null : FurnitureCatalog.Find(GameBindings.CatalogIdOf(target));
        }

        private static string PathFor(int player)
        {
            return Path.Combine(SavePaths.Folder(Kind), "player" + (player + 1) + ".txt");
        }

        private static Favorites Load(int player)
        {
            try
            {
                string path = PathFor(player);
                string text = File.Exists(path) ? File.ReadAllText(path) : null;
                return Favorites.Parse(text, id => FurnitureCatalog.Find(id) != null);
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("Favorites: couldn't read player " + (player + 1) + "'s list: " + e.Message);
                return new Favorites();
            }
        }

        private void Save(bool starred)
        {
            try
            {
                SaveFiles.WriteWithBackups(PathFor(Player), _favorites.Serialize(), 2);
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("Favorites: couldn't save player " + (Player + 1) + "'s list: " + e.Message);
                _session.Status = (starred ? "Starred" : "Un-starred") + ", but it couldn't be saved.";
            }
        }
    }
}

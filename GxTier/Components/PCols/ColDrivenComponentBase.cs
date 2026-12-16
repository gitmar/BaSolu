
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;

using GxShared.Cols;
using GxShared.Cols.Models;
using GxShared.Helpers;

using Microsoft.AspNetCore.Components;

namespace GxTie.Components.PCols
{
    public abstract class ColDrivenComponentBase : ComponentBase
    {
        [Parameter] public int Idorg { get; set; }
        [Parameter] public ColPrefContext PColCtx { get; set; } = default!;
        [Parameter] public IColumnPreferencesReader? PrefReader { get; set; }

        protected List<LSelCol> LoadedColumns { get; private set; } = [];
        protected string? LoadError;
        protected int LoadTicket;
        protected bool IsLoading;
        private (int, int, int, int, int)? _loadedKey;

        protected async Task EnsureColumnsLoadedAsync()
        {
            var key = (
                Idorg,
                PColCtx.Totyp,
                PColCtx.Efrm,
                PColCtx.Styp,
                PColCtx.Stat
            );

            if (_loadedKey == key)
                return;

            _loadedKey = key;

            await LoadColumnsAsync($"{key}");
            Console.WriteLine($"COLUMNS CHARGEES {LoadedColumns.Count}");
        }

        protected async Task LoadColumnsAsync(string key)
        {
            IsLoading = true;
            var inkey = key;
            var ticket = ++LoadTicket;
            LoadError = null;

            if (Idorg <= 0)
            {
                LoadedColumns = new();
                LoadError = "Organisation non définie (Idorg = 0).";
                inkey = null;              // retry on the next parameter update
                return;
            }
            if (PrefReader is null)
            {
                LoadedColumns = new();
                LoadError = "Lecteur de colonnes non fourni (PrefReader).";
                inkey = null;
                return;
            }

            try
            {
                var loaded = await PrefReader.LoadAsync(Idorg, PColCtx);
                if (ticket != LoadTicket) return;           // a newer request replaced this one
                LoadedColumns = loaded.InDisplayOrder().ToList();
            }
            catch (Exception ex)
            {
                if (ticket != LoadTicket) return;
                LoadedColumns = new();
                var status = (ex as HttpRequestException)?.StatusCode;
                LoadError = "Colonnes indisponibles" + (status is null ? "." : $" (HTTP {(int)status}).");
            }
            finally
            {
                if (ticket == LoadTicket) IsLoading = false;
            }
        }       
    }
}

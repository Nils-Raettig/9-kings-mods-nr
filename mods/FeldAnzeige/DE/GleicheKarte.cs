using System;
using Cards;
using Core.Kingdoms;
using GameplayInterface;
using UnityEngine;
using UnityEngine.EventSystems;

namespace NineKingsFeldAnzeige;

/// <summary>
/// Findet die Karte unter der Maus, auf einem Feld oder in der Hand. Die Feldanzeige unterlegt damit die übrigen
/// Felder mit derselben Karte grün, so wie beim Ziehen einer Karte. Verglichen wird der interne Kartenname,
/// die Stufe spielt keine Rolle.
/// </summary>
internal class GleicheKarte
{
    private const float PruefSekunden = 0.05f;

    /// <summary>Interner Name der Karte unter der Maus, sonst null.</summary>
    public string Name { get; private set; }

    /// <summary>Feld unter der Maus, sonst IntPtr.Zero (z. B. bei einer Handkarte).</summary>
    public IntPtr Area { get; private set; }

    private float _naechste;
    private bool _feldDefekt, _handDefekt;
    private PointerEventData _zeiger;
    private IntPtr _zeigerSystem;
    private Il2CppSystem.Collections.Generic.List<RaycastResult> _treffer;

    /// <summary>Name ohne den Zusatz, den Unity kopierten Karten anhängt.</summary>
    public static string NameOf(Core.Itens.CardSo card)
    {
        try
        {
            var n = card == null ? null : card.name?.Replace("(Clone)", "").Trim();
            return string.IsNullOrEmpty(n) ? null : n;
        }
        catch { return null; }
    }

    /// <summary>Einmal pro Bild aufrufen. true = unter der Maus ist jetzt eine andere Karte oder keine mehr.</summary>
    public bool Tick(bool aktiv)
    {
        if (aktiv && Time.realtimeSinceStartup < _naechste) return false;
        _naechste = Time.realtimeSinceStartup + PruefSekunden;

        string name = null;
        IntPtr feld = IntPtr.Zero;
        if (aktiv && ImDurchlauf())
        {
            // Handkarten liegen vor den Feldern.
            name = Handkarte();
            if (name == null) name = Feldkarte(out feld);
        }
        if (name == Name && feld == Area) return false;
        Name = name;
        Area = feld;
        return true;
    }

    private static bool ImDurchlauf()
    {
        try { return GameplayUI.Instance != null; } catch { return false; }
    }

    private string Feldkarte(out IntPtr feld)
    {
        feld = IntPtr.Zero;
        if (_feldDefekt) return null;
        try
        {
            var areas = KingdomAreaManager.areas;
            if (areas == null) return null;
            for (int i = 0; i < areas.Length; i++)
            {
                var a = areas[i];
                if (a == null || !a.m_IsMouseOver || !a.Unlocked || !a.HasPlaced) continue;
                feld = a.Pointer;
                return NameOf(a.Placed);
            }
        }
        catch (Exception e)
        {
            _feldDefekt = true;
            Plugin.Logger.LogWarning("Mausposition über den Feldern nicht lesbar, gleiche Karten werden dort nur beim Ziehen markiert: " + e.Message);
        }
        return null;
    }

    /// <summary>
    /// Karte in der Hand unter der Maus. Gefragt wird das Ereignissystem des Spiels: Es liefert bei sich
    /// überlappenden Karten die vorderste und nichts, wenn ein Fenster davor liegt.
    /// </summary>
    private string Handkarte()
    {
        if (_handDefekt) return null;
        try
        {
            var hand = GameplayUI.HandCards;
            if (hand == null || hand.CardsCount == 0) return null;
            var system = EventSystem.current;
            if (system == null) return null;
            if (_zeiger == null || _zeigerSystem != system.Pointer)
            {
                _zeiger = new PointerEventData(system);
                _zeigerSystem = system.Pointer;
            }
            Vector3 maus = Input.mousePosition;
            _zeiger.position = new Vector2(maus.x, maus.y);
            _treffer ??= new Il2CppSystem.Collections.Generic.List<RaycastResult>();
            _treffer.Clear();
            system.RaycastAll(_zeiger, _treffer);
            if (_treffer.Count == 0) return null;
            var vorn = _treffer[0].gameObject;
            var karte = vorn == null ? null : vorn.GetComponentInParent<HandCard>();
            // Dieselbe Klasse zeigt auch Karten in anderen Fenstern an: nur die eigene Hand zählt.
            if (karte == null || !InDerHand(hand, karte)) return null;
            return NameOf(karte.Card);
        }
        catch (Exception e)
        {
            _handDefekt = true;
            Plugin.Logger.LogWarning("Handkarte unter der Maus nicht lesbar, gleiche Karten werden dort nur beim Ziehen markiert: " + e.Message);
        }
        return null;
    }

    private static bool InDerHand(GameplayUI_HandCards hand, HandCard karte)
    {
        var karten = hand.m_Cards;
        int n = karten == null ? 0 : karten.Count;
        for (int i = 0; i < n; i++)
            if (karten[i] != null && karten[i].Pointer == karte.Pointer) return true;
        return false;
    }
}

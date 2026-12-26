using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Challenges;
using Core;
using Core.Entities;
using Difficulty;
using Gameplay;
using KingManagement;
using MainMenuUI;
using SaveSystemV2;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Input = UnityEngine.Input;

namespace NineKingsRuns
{
    /// <summary>Gibt die Aufrufe von Unity weiter. Hält selbst nichts, weil Unity nur einfache Typen an dieser Stelle kennt.</summary>
    public class Takt : MonoBehaviour
    {
        public Takt(IntPtr ptr) : base(ptr) { }

        private static readonly Fenster Liste = new Fenster();

        private void Update() { Liste.Update(); }
        private void OnGUI() { Liste.OnGUI(); }
    }

    /// <summary>Die Knöpfe im Einzelspielermenü und auf der Questkarte und die Liste, die sie öffnen.</summary>
    internal sealed class Fenster
    {
        private const float Zeilenhoehe = 104f;

        private static MainMenuUI_Main.SingleplayerPanel _panel;
        private static ChallengeUI_NavigationUI _karte;
        private static GameObject _knopf, _questKnopf;
        private static bool _knopfFehler, _questKnopfFehler, _offen;
        private static bool _quests;          // Die Liste zeigt Quests statt Runs.
        private static bool _karteFrei, _karteBeweglich;
        private static int _karteFreigeben = -1;
        private static List<Lauf> _laeufe = new List<Lauf>();
        private static string _meldung = "";
        private static Lauf _nachfrage;       // zum Löschen angeklickt, wartet auf die Bestätigung
        private static float _rollen;

        private readonly List<KeyValuePair<Rect, Action>> _klicks = new List<KeyValuePair<Rect, Action>>();
        private readonly Dictionary<string, Texture2D> _gesichter = new Dictionary<string, Texture2D>();
        private float _maxRollen, _stilFaktor = -1f;
        private Font _schriftart;
        private bool _schriftGesucht, _zeichenFehler;
        private GUIStyle _titel, _name, _text, _rechts, _mitte;

        private static readonly Color Hintergrund = new Color(0.06f, 0.10f, 0.12f, 0.98f), Flaeche = new Color(0.10f, 0.16f, 0.18f, 1f),
            FlaecheAktiv = new Color(0.12f, 0.23f, 0.23f, 1f), Rand = new Color(0.85f, 0.68f, 0.32f, 1f), Hell = new Color(0.95f, 0.93f, 0.86f, 1f),
            Gedimmt = new Color(0.66f, 0.72f, 0.72f, 1f), Warnung = new Color(1f, 0.62f, 0.42f, 1f);

        private static string T(string deutsch, string englisch) { return Spielsprache.Deutsch ? deutsch : englisch; }

        // ------------------------------------------------------------------ Knopf im Einzelspielermenü

        internal static void PanelOffen(MainMenuUI_Main menue)
        {
            MainMenuUI_Main.SingleplayerPanel panel = menue == null ? null : menue._singleplayerPanel;
            if (panel == null)
            {
                Plugin.Logger.LogWarning("Einzelspielermenü nicht gefunden.");
                return;
            }
            _panel = panel;
            KnopfAnlegen();
            KnopfAuffrischen();
        }

        private static void KnopfAnlegen()
        {
            if (_knopf != null || _knopfFehler) return;
            try
            {
                Button vorlage = _panel.newRunBtn;
                if (vorlage == null) return;
                GameObject go = Kopie(vorlage, "NineKingsRunsBtn", () => Oeffnen(voll: false, quests: false));
                go.transform.SetSiblingIndex(vorlage.transform.GetSiblingIndex() + 1);
                go.SetActive(true);
                _knopf = go;
                Plugin.Logger.LogInfo("Knopf im Einzelspielermenü eingefügt.");
            }
            catch (Exception e)
            {
                _knopfFehler = true;
                Plugin.Logger.LogError("Knopf im Einzelspielermenü nicht einfügbar: " + e);
            }
        }

        private static GameObject Kopie(Button vorlage, string name, Action tun)
        {
            GameObject go = UnityEngine.Object.Instantiate(vorlage.gameObject, vorlage.transform.parent);
            go.name = name;
            // Übersetzungs-Komponenten entfernen, sonst überschreiben sie die Beschriftung.
            foreach (Component c in go.GetComponentsInChildren<Component>(true))
            {
                if (c == null) continue;
                string typ = c.GetIl2CppType().Name;
                if (typ.IndexOf("Locali", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    typ.IndexOf("Translat", StringComparison.OrdinalIgnoreCase) >= 0) UnityEngine.Object.Destroy(c);
            }
            var knopf = go.GetComponent<Button>();
            knopf.onClick = new Button.ButtonClickedEvent();
            knopf.onClick.AddListener((UnityAction)tun);
            return go;
        }

        internal static void KnopfAuffrischen()
        {
            try
            {
                if (_knopf != null)
                {
                    int runs = Plugin.Ablage.Alle().Count;
                    Beschriften(_knopf, T("Alle Runs", "All runs"), runs);
                    if (_panel != null && _panel.newRunBtn != null) BelegungAnhaengen(_panel.newRunBtn.gameObject, runs);
                }
                if (_questKnopf != null) Beschriften(_questKnopf, T("Laufende Quests", "Quests in progress"), Plugin.Ablage.Quests().Count);
            }
            catch (Exception e) { Plugin.Logger.LogWarning("Knopf nicht beschriftet: " + e.Message); }
        }

        private static void Beschriften(GameObject knopf, string name, int anzahl)
        {
            string text = name + Belegung(anzahl);
            foreach (TMP_Text t in knopf.GetComponentsInChildren<TMP_Text>(true)) if (t != null && t.text != text) t.text = text;
        }

        private static string Belegung(int anzahl) { return " (" + anzahl + "/" + Plugin.Hoechstzahl.Value + ")"; }

        /// <summary>Hängt die Zahl an die Beschriftung des Spiels an, damit sie in jeder Sprache stimmt. Eine frühere Zahl wird ersetzt.</summary>
        private static void BelegungAnhaengen(GameObject knopf, int anzahl)
        {
            foreach (TMP_Text t in knopf.GetComponentsInChildren<TMP_Text>(true))
            {
                if (t == null || string.IsNullOrWhiteSpace(t.text)) continue;
                string text = Regex.Replace(t.text, @"\s*\(\d+/\d+\)$", "") + Belegung(anzahl);
                if (t.text == text) continue;
                t.enableWordWrapping = false; // Der Knopf ist schmaler als der längere Text, rechts daneben ist Platz.
                t.text = text;
            }
        }

        // ------------------------------------------------------------------ Knopf auf der Questkarte

        internal static void KarteOffen(ChallengeUI_NavigationUI karte)
        {
            _karte = karte;
            if (_questKnopf == null && !_questKnopfFehler)
            {
                try
                {
                    // Kopie des Zurück-Knopfs oben links, rechts daneben und breiter.
                    Button vorlage = karte._backBtn;
                    GameObject go = Kopie(vorlage, "NineKingsQuestsBtn", () => Oeffnen(voll: false, quests: true));
                    var alt = vorlage.GetComponent<RectTransform>();
                    var neu = go.GetComponent<RectTransform>();
                    float breite = alt.sizeDelta.x * 2f;
                    neu.sizeDelta = new Vector2(breite, alt.sizeDelta.y);
                    neu.anchoredPosition = alt.anchoredPosition + new Vector2((alt.sizeDelta.x + breite) / 2f + 20f, 0f);
                    // Das Pfeilbild des Zurück-Knopfs gehört nicht dazu.
                    Transform bild = go.transform.Find("Image");
                    if (bild != null) bild.gameObject.SetActive(false);
                    foreach (TMP_Text t in go.GetComponentsInChildren<TMP_Text>(true))
                    {
                        t.enableWordWrapping = false;
                        t.enableAutoSizing = true;
                        t.fontSizeMax = t.fontSize;
                        t.fontSizeMin = t.fontSize * 0.5f;
                    }
                    go.SetActive(true);
                    _questKnopf = go;
                    Plugin.Logger.LogInfo("Knopf auf der Questkarte eingefügt.");
                }
                catch (Exception e)
                {
                    _questKnopfFehler = true;
                    Plugin.Logger.LogError("Knopf auf der Questkarte nicht einfügbar: " + e);
                }
            }
            KnopfAuffrischen();
        }

        // ------------------------------------------------------------------ Öffnen, schließen, bedienen

        internal static void Oeffnen(bool voll, bool quests = false)
        {
            if (_offen) return;
            _quests = quests;
            _nachfrage = null;
            _rollen = 0f;
            _meldung = voll && quests
                ? T("Alle Plätze sind belegt. Spiel eine Quest zu Ende oder lösche eine, dann kannst du eine neue starten.",
                    "All slots are taken. Finish or delete a quest to start a new one.")
                : voll
                ? T("Alle Plätze sind belegt. Spiel einen Run zu Ende oder lösche einen, dann kannst du einen neuen starten.",
                    "All slots are taken. Finish or delete a run to start a new one.")
                : "";
            Einlesen();
            _offen = true;
            Sperren(true);
        }

        private static void Schliessen()
        {
            if (!_offen) return;
            _offen = false;
            Sperren(false);
            KnopfAuffrischen();
        }

        private static void Einlesen()
        {
            try { _laeufe = _quests ? Plugin.Ablage.Quests() : Plugin.Ablage.Alle(); }
            catch (Exception e)
            {
                _laeufe = new List<Lauf>();
                _meldung = T("Die Runs sind nicht lesbar: ", "The runs cannot be read: ") + e.Message;
                Plugin.Logger.LogError("Runs nicht lesbar: " + e);
            }
        }

        /// <summary>Solange die Liste offen ist, sollen Klicks nicht im Menü dahinter landen.</summary>
        private static void Sperren(bool an)
        {
            try
            {
                if (_quests) { KarteSperren(an); return; }
                if (_panel == null) return;
                if (_panel._canvasGroup != null) _panel._canvasGroup.blocksRaycasts = !an;
                CanvasGroup menue = _panel.controller == null ? null : _panel.controller._canvasGroup;
                if (menue != null) menue.blocksRaycasts = !an;
            }
            catch (Exception e) { Plugin.Logger.LogWarning("Menü nicht gesperrt: " + e.Message); }
        }

        private static void KarteSperren(bool an)
        {
            ChallengeUI karte = ChallengeUI.Instance;
            if (karte == null) return;
            if (!an)
            {
                // Nicht sofort: Die Taste Esc, die diese Liste schließt, führt auf der Karte sonst gleich ins Hauptmenü.
                _karteFreigeben = Time.frameCount + 2;
                return;
            }
            if (_karteFreigeben < 0)
            {
                _karteFrei = karte.m_InteractionEnabled;
                _karteBeweglich = karte.movementController._controlsEnabled;
            }
            _karteFreigeben = -1;
            karte.EnableInteraction(false);
        }

        private static void KarteFreigeben()
        {
            _karteFreigeben = -1;
            try
            {
                ChallengeUI karte = ChallengeUI.Instance;
                if (karte == null) return;
                karte.EnableInteraction(_karteFrei);
                karte.movementController._controlsEnabled = _karteBeweglich;
            }
            catch (Exception e) { Plugin.Logger.LogWarning("Questkarte nicht freigegeben: " + e.Message); }
        }

        private static bool MenueSichtbar()
        {
            if (_quests)
            {
                try { return _karte != null && ChallengeUI.Instance != null; }
                catch { return false; }
            }
            try { return _panel != null && _panel.newRunBtn != null && _panel.newRunBtn.gameObject.activeInHierarchy; }
            catch { return false; }
        }

        internal void Update()
        {
            if (_karteFreigeben >= 0 && Time.frameCount >= _karteFreigeben) KarteFreigeben();
            if (!_offen) return;
            if (!MenueSichtbar()) { Schliessen(); return; }
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (_nachfrage != null) _nachfrage = null; else Schliessen();
                return;
            }
            float rad = Input.mouseScrollDelta.y;
            if (rad != 0f) _rollen = Mathf.Clamp(_rollen - rad * 60f, 0f, _maxRollen);
            if (!Input.GetMouseButtonDown(0)) return;
            var m = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y);
            for (int i = _klicks.Count - 1; i >= 0; i--)
            {
                if (!_klicks[i].Key.Contains(m)) continue;
                Action tun = _klicks[i].Value;
                _klicks.Clear();
                tun();
                return;
            }
        }

        private static void Weiterspielen(Lauf lauf)
        {
            if (_quests) { QuestWeiterspielen(lauf); return; }
            try
            {
                if (!lauf.Aktiv)
                {
                    // Erst prüfen, dann tauschen: Ein Run, den diese Spielversion nicht laden kann, bleibt geparkt.
                    var stand = SaveSystem.LoadCustom<GameSnapshot>(lauf.Datei);
                    string grund = "";
                    if (stand == null || !GameSnapshotFiles.TryValidateSnapshotForLoading(stand, out grund))
                    {
                        Plugin.Logger.LogWarning("Run nicht ladbar: " + Path.GetFileName(lauf.Datei) + ". " + grund);
                        _meldung = T("Diese Spielversion kann den Run nicht laden. Er bleibt unverändert in der Liste. ",
                                     "This version of the game cannot load the run. It stays in the list unchanged. ") + grund;
                        return;
                    }
                    Plugin.Ablage.Wechseln(lauf.Datei);
                }
                Schliessen();
                _panel.RefreshSnapshotNavigation();
                _panel.ContinueButton_Click();
            }
            catch (Exception e)
            {
                Plugin.Logger.LogError("Wechsel nicht möglich: " + e);
                Einlesen();
                _meldung = T("Der Wechsel hat nicht geklappt: ", "Switching failed: ") + e.Message;
            }
        }

        private static void QuestWeiterspielen(Lauf lauf)
        {
            try
            {
                string grund = Quests.Fortsetzen(lauf);
                if (grund == null)
                {
                    // Die Karte bleibt gesperrt, das Spiel blendet gerade zum Kampffeld über.
                    _offen = false;
                    return;
                }
                Plugin.Logger.LogWarning("Quest nicht ladbar: " + Path.GetFileName(lauf.Datei) + ". " + grund);
                _meldung = T("Diese Spielversion kann die Quest nicht laden. Sie bleibt unverändert in der Liste. ",
                             "This version of the game cannot load the quest. It stays in the list unchanged. ") + grund;
            }
            catch (Exception e)
            {
                Plugin.Logger.LogError("Quest nicht fortsetzbar: " + e);
                _meldung = T("Das Laden hat nicht geklappt: ", "Loading failed: ") + e.Message;
            }
        }

        private static void Loeschen(Lauf lauf)
        {
            _nachfrage = null;
            try
            {
                Plugin.Ablage.Loeschen(lauf);
                _meldung = "";
                if (!_quests) _panel.RefreshSnapshotNavigation();
            }
            catch (Exception e)
            {
                Plugin.Logger.LogError("Löschen nicht möglich: " + e);
                _meldung = T("Löschen hat nicht geklappt: ", "Deleting failed: ") + e.Message;
            }
            Einlesen();
            KnopfAuffrischen();
        }

        private static void NeuerRun()
        {
            Schliessen();
            _panel.NewRunButton_Click(); // prüft selbst, ob noch ein Platz frei ist
        }

        // ------------------------------------------------------------------ Zeichnen

        internal void OnGUI()
        {
            if (!_offen || _zeichenFehler || Event.current.type != EventType.Repaint) return;
            try { Zeichnen(); }
            catch (Exception e)
            {
                _zeichenFehler = true;
                Plugin.Logger.LogError("Liste nicht anzeigbar: " + e);
                Schliessen();
            }
        }

        private void Zeichnen()
        {
            Stile();
            _klicks.Clear();
            GUI.depth = -1000;

            float f = Schrift.Faktor;
            float breite = Mathf.Min(1180f * f, Screen.width - 24f), rand = 24f * f, innen = breite - 2f * rand;
            float hMeldung = _meldung.Length == 0 ? 0f : _text.CalcHeight(new GUIContent(_meldung), innen) + 12f * f;
            float kopf = 74f * f, fuss = 116f * f, zeile = Zeilenhoehe * f;
            float gebraucht = Mathf.Max(1, _laeufe.Count) * zeile;
            float platz = Mathf.Max(zeile, Mathf.Min(gebraucht, Screen.height - 24f - kopf - fuss - hMeldung));
            float hoehe = kopf + hMeldung + platz + fuss;
            var r = new Rect((Screen.width - breite) / 2f, (Screen.height - hoehe) / 2f, breite, hoehe);

            Fuellen(new Rect(0, 0, Screen.width, Screen.height), new Color(0f, 0f, 0f, 0.6f));
            _klicks.Add(new KeyValuePair<Rect, Action>(new Rect(0, 0, Screen.width, Screen.height), Schliessen));
            Rahmen(r, Hintergrund, Rand, 2f * f);
            _klicks.Add(new KeyValuePair<Rect, Action>(r, delegate { }));

            Schreiben(new Rect(r.x + rand, r.y + 14f * f, innen, 48f * f),
                (_quests ? T("Laufende Quests", "Quests in progress") : T("Deine Runs", "Your runs")) + "  " + _laeufe.Count + " / " + Plugin.Hoechstzahl.Value, _titel, Rand);
            var groesser = new Rect(r.xMax - rand - 44f * f, r.y + 20f * f, 44f * f, 36f * f);
            Knopf(groesser, "A+", Gedimmt, () => Schrift.Aendern(1));
            Knopf(new Rect(groesser.x - 52f * f, groesser.y, groesser.width, groesser.height), "A−", Gedimmt, () => Schrift.Aendern(-1));
            if (hMeldung > 0f) Schreiben(new Rect(r.x + rand, r.y + kopf - 6f * f, innen, hMeldung), _meldung, _text, Warnung);

            _maxRollen = Mathf.Max(0f, gebraucht - platz);
            _rollen = Mathf.Min(_rollen, _maxRollen);
            var liste = new Rect(r.x + rand, r.y + kopf + hMeldung, innen, platz);
            if (_laeufe.Count == 0)
                Schreiben(liste, _quests ? T("Noch keine Quest gespeichert.", "No quests saved yet.") : T("Noch keine Runs vorhanden.", "No runs yet."), _mitte, Gedimmt);
            GUI.BeginGroup(liste);
            for (int i = 0; i < _laeufe.Count; i++)
            {
                float y = i * zeile - _rollen;
                if (y + zeile > 0f && y < platz) Zeile(_laeufe[i], new Rect(0f, y, innen, zeile - 8f * f), liste, f);
            }
            GUI.EndGroup();

            float yFuss = r.yMax - fuss;
            Schreiben(new Rect(r.x + rand, yFuss + 6f * f, innen, 28f * f),
                _quests
                ? T("Quests speichern ab jetzt nach jedem Jahr. Eine neue startest du auf der Karte.", "Quests are now saved after every year. Start a new one on the map.")
                : T("Startest du einen neuen Run, bleibt der aktive in dieser Liste erhalten.", "When you start a new run, the active one stays in this list."), _text, Gedimmt);
            float bKnopf = 230f * f, hKnopf = 48f * f, yKnopf = r.yMax - rand - hKnopf;
            if (!_quests) Knopf(new Rect(r.x + rand, yKnopf, bKnopf, hKnopf), T("Neuer Run", "New run") + Belegung(_laeufe.Count), Hell, NeuerRun);
            Knopf(new Rect(r.xMax - rand - bKnopf, yKnopf, bKnopf, hKnopf), T("Zurück", "Back"), Hell, Schliessen);
        }

        /// <summary>Zeichnet eine Zeile. 'r' gilt innerhalb der Liste, Klickflächen brauchen den Versatz auf den Bildschirm.</summary>
        private void Zeile(Lauf l, Rect r, Rect liste, float f)
        {
            Rahmen(r, l.Aktiv ? FlaecheAktiv : Flaeche, l.Aktiv ? Rand : new Color(0.25f, 0.34f, 0.35f, 1f), 1f * f);
            float x = r.x + 14f * f, bild = r.height - 20f * f;
            Texture2D gesicht = l.Lesbar ? Gesicht(l.Koenig) : null;
            if (gesicht != null)
            {
                float v = (float)gesicht.width / Mathf.Max(1, gesicht.height);
                float b = v >= 1f ? bild : bild * v, h = v >= 1f ? bild / v : bild;
                GUI.DrawTexture(new Rect(x + (bild - b) / 2f, r.y + 10f * f + (bild - h) / 2f, b, h), gesicht);
            }
            x += bild + 16f * f;

            float knopfB = 170f * f, knopfH = 38f * f, knoepfe = 2f * knopfB + 10f * f;
            float textB = r.xMax - 14f * f - knoepfe - 14f * f - x;
            string titel = l.Lesbar ? (_quests ? OhneTags(Quests.Name(l)) : Koenigsname(l.Koenig)) + ", " + T("Jahr ", "year ") + l.Jahr : T("Nicht lesbarer Spielstand", "Unreadable save");
            Schreiben(new Rect(x, r.y + 8f * f, textB, 32f * f), titel + (l.Aktiv ? "   (" + T("aktiv", "active") + ")" : ""), _name, l.Aktiv ? Rand : Hell);
            Schreiben(new Rect(x, r.y + 40f * f, textB, 24f * f), l.Lesbar ? Einzelheiten(l) : Path.GetFileName(l.Datei), _text, Hell);
            Schreiben(new Rect(x, r.y + 64f * f, textB, 24f * f),
                (l.Gegner.Count > 0 ? T("Gegner: ", "Enemies: ") + string.Join(", ", l.Gegner.Select(Kurzname)) : ""), _text, Gedimmt);

            float kx = r.xMax - 14f * f - knoepfe, ky = r.y + 12f * f;
            Schreiben(new Rect(kx, r.yMax - 34f * f, knoepfe, 24f * f),
                T("Gespeichert ", "Saved ") + l.Gespeichert.ToString(T("dd.MM.yyyy, HH:mm", "yyyy-MM-dd, HH:mm")), _rechts, Gedimmt);
            var links = new Rect(kx, ky, knopfB, knopfH);
            var rechts = new Rect(kx + knopfB + 10f * f, ky, knopfB, knopfH);
            if (_nachfrage == l)
            {
                KnopfInListe(links, liste, T("Wirklich löschen", "Really delete"), Warnung, () => Loeschen(l));
                KnopfInListe(rechts, liste, T("Behalten", "Keep"), Hell, () => _nachfrage = null);
                return;
            }
            if (l.Lesbar) KnopfInListe(links, liste, T("Fortsetzen", "Continue"), Hell, () => Weiterspielen(l));
            KnopfInListe(rechts, liste, T("Löschen", "Delete"), Gedimmt, () => _nachfrage = l);
        }

        private static string Einzelheiten(Lauf l)
        {
            var teile = new List<string>();
            if (_quests) teile.Add(Koenigsname(l.Koenig));
            string s = Schwierigkeit(l.Schwierigkeit);
            if (s.Length > 0) teile.Add(s);
            if (l.Leben >= 0) teile.Add(l.Leben + " " + (l.Leben == 1 ? T("Leben", "life") : T("Leben", "lives")));
            if (l.Spielzeit >= 0) teile.Add(T("Spielzeit ", "played ") + (int)(l.Spielzeit / 3600) + ":" + ((int)(l.Spielzeit / 60) % 60).ToString("00") + " h");
            return string.Join("   |   ", teile);
        }

        private void KnopfInListe(Rect r, Rect liste, string text, Color farbe, Action tun)
        {
            var schirm = new Rect(r.x + liste.x, r.y + liste.y, r.width, r.height);
            float oben = Mathf.Max(schirm.y, liste.y), unten = Mathf.Min(schirm.yMax, liste.yMax);
            Knopf(r, new Rect(schirm.x, oben, schirm.width, Mathf.Max(0f, unten - oben)), text, farbe, tun);
        }

        private void Knopf(Rect r, string text, Color farbe, Action tun) { Knopf(r, r, text, farbe, tun); }

        private void Knopf(Rect r, Rect klick, string text, Color farbe, Action tun)
        {
            var m = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y);
            bool drauf = klick.Contains(m);
            Rahmen(r, drauf ? new Color(0.24f, 0.36f, 0.36f, 1f) : new Color(0.15f, 0.23f, 0.25f, 1f), drauf ? Rand : new Color(0.40f, 0.50f, 0.50f, 1f), 1.5f);
            Schreiben(r, text, _mitte, drauf ? Color.white : farbe);
            _klicks.Add(new KeyValuePair<Rect, Action>(klick, tun));
        }

        private static void Rahmen(Rect r, Color innen, Color rand, float dicke)
        {
            Fuellen(r, rand);
            Fuellen(new Rect(r.x + dicke, r.y + dicke, r.width - 2f * dicke, r.height - 2f * dicke), innen);
        }

        private static void Fuellen(Rect r, Color c)
        {
            Color alt = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = alt;
        }

        private static void Schreiben(Rect r, string text, GUIStyle stil, Color c)
        {
            Color alt = GUI.color;
            GUI.color = c;
            GUI.Label(r, text, stil);
            GUI.color = alt;
        }

        private void Stile()
        {
            SchriftartSuchen();
            if (_titel != null && Mathf.Approximately(_stilFaktor, Schrift.Faktor)) return;
            _stilFaktor = Schrift.Faktor;
            _titel = Stil(30f, TextAnchor.MiddleLeft, false);
            _name = Stil(23f, TextAnchor.MiddleLeft, false);
            _text = Stil(17f, TextAnchor.UpperLeft, true);
            _rechts = Stil(16f, TextAnchor.UpperRight, false);
            _mitte = Stil(19f, TextAnchor.MiddleCenter, false);
        }

        private GUIStyle Stil(float groesse, TextAnchor lage, bool umbruch)
        {
            var s = new GUIStyle(GUI.skin.label) { fontSize = Schrift.Px(groesse), alignment = lage, wordWrap = umbruch, richText = false };
            s.clipping = TextClipping.Clip;
            s.normal.textColor = Color.white;
            if (_schriftart != null) s.font = _schriftart;
            return s;
        }

        private void SchriftartSuchen()
        {
            if (_schriftGesucht) return;
            _schriftGesucht = true;
            try
            {
                Button vorlage = _quests ? _karte._backBtn : _panel.newRunBtn;
                TMP_Text t = vorlage.GetComponentInChildren<TMP_Text>(true);
                if (t != null && t.font != null) _schriftart = t.font.sourceFontFile;
            }
            catch (Exception e) { Plugin.Logger.LogWarning("Spielschrift nicht gefunden: " + e.Message); }
        }

        // ------------------------------------------------------------------ Namen und Bilder aus dem Spiel

        private static KingSo Koenig(string intern)
        {
            CardOwnership wer;
            if (!Enum.TryParse(intern, true, out wer) && !Enum.TryParse("KingOf" + intern, true, out wer)) return null;
            try { return KingManager.kings?.GetEntry(wer)?.King; }
            catch { return null; }
        }

        private static string Koenigsname(string intern)
        {
            string name = null;
            try { name = OhneTags(Koenig(intern)?.selectionName); } catch { }
            return string.IsNullOrWhiteSpace(name) ? Ersatzname(intern, false) : name;
        }

        private static string Kurzname(string intern) { return Ersatzname(intern, true); }

        private static string Ersatzname(string intern, bool kurz)
        {
            bool de = Spielsprache.Deutsch;
            string artikel, wort;
            switch (intern)
            {
                case "Nothing": artikel = "des"; wort = de ? "Nichts" : "Nothing"; break;
                case "Spells": artikel = "der"; wort = de ? "Zauber" : "Spells"; break;
                case "Blood": artikel = "des"; wort = de ? "Blutes" : "Blood"; break;
                case "Greed": artikel = "der"; wort = de ? "Gier" : "Greed"; break;
                case "Progress": artikel = "des"; wort = de ? "Fortschritts" : "Progress"; break;
                case "Stone": artikel = "des"; wort = de ? "Steins" : "Stone"; break;
                case "Nomads": artikel = "der"; wort = de ? "Nomaden" : "Nomads"; break;
                case "Nature": artikel = "der"; wort = de ? "Natur" : "Nature"; break;
                case "Time": artikel = "der"; wort = de ? "Zeit" : "Time"; break;
                default: return intern;
            }
            if (kurz) return de ? wort.Replace("Blutes", "Blut").Replace("Fortschritts", "Fortschritt").Replace("Steins", "Stein") : wort;
            return de ? "König " + artikel + " " + wort : "King of " + wort;
        }

        private static string Schwierigkeit(string intern)
        {
            if (string.IsNullOrEmpty(intern)) return "";
            try
            {
                string n = OhneTags(DifficultySO.Instance?.GetLevel(intern)?.GetLocalizedName());
                if (!string.IsNullOrWhiteSpace(n)) return n;
            }
            catch { }
            return intern.Replace("Difficulty_", "");
        }

        private static string OhneTags(string s)
        {
            return s == null ? null : System.Text.RegularExpressions.Regex.Replace(s, "<[^>]*>", "").Trim();
        }

        private Texture2D Gesicht(string koenig)
        {
            Texture2D fertig;
            if (_gesichter.TryGetValue(koenig, out fertig)) return fertig;
            _gesichter[koenig] = null;
            try
            {
                Sprite bild = Koenig(koenig)?.Face;
                if (bild == null || bild.texture == null) return null;
                // Das Gesicht liegt in einem größeren Sammelbild, das sich nicht direkt auslesen lässt. Deshalb der Umweg über die Grafikkarte.
                Texture2D quelle = bild.texture;
                Rect teil = bild.textureRect;
                float f = Mathf.Min(1f, 160f / Mathf.Max(teil.width, teil.height));
                int w = Mathf.Max(1, Mathf.RoundToInt(teil.width * f)), h = Mathf.Max(1, Mathf.RoundToInt(teil.height * f));
                RenderTexture rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                RenderTexture vorher = RenderTexture.active;
                try
                {
                    Graphics.Blit(quelle, rt, new Vector2(teil.width / quelle.width, teil.height / quelle.height),
                        new Vector2(teil.x / quelle.width, teil.y / quelle.height));
                    RenderTexture.active = rt;
                    fertig = new Texture2D(w, h, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Point };
                    fertig.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                    fertig.Apply();
                    _gesichter[koenig] = fertig;
                }
                finally
                {
                    RenderTexture.active = vorher;
                    RenderTexture.ReleaseTemporary(rt);
                }
            }
            catch (Exception e) { Plugin.Logger.LogWarning("Bild für " + koenig + " nicht lesbar: " + e.Message); }
            return fertig;
        }
    }
}

// Social90FM - Copyright (c) 2026 Superlongevity - Licenza MIT
// A fine partita, anche con il risultato istantaneo, mostra una card con loghi, squadre, risultato e marcatori.
// Legge soltanto: non modifica la partita, non tocca i salvataggi.
// Il QR passa la card al telefono dentro la rete di casa. Su internet chiede solo a GitHub, una volta per avvio,
// se c'e' una versione nuova: non invia dati e non scarica nulla. Si spegne con un file "no-update-check.txt".
using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using FM.Match;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using SI.Bindable;
using SI.Core;
using SI.Match;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;

[assembly: System.Reflection.AssemblyVersion(Social90FM.Plugin.Versione + ".0")]

namespace Social90FM
{
    [BepInPlugin("superlongevity.social90fm", "Social90FM", Plugin.Versione)]
    public class Plugin : BasePlugin
    {
        internal const string Versione = "0.12.0";
        internal static ManualLogSource Registro;
        internal static string Cartella { get { return Path.Combine(Paths.PluginPath, "Social90FM"); } }

        public override void Load()
        {
            Registro = Log;
            TogliVecchieNote();
            AddComponent<Lettore>();
            Registro.LogInfo("Social90FM " + Versione + " pronto.");
        }

        // Fino alla 0.7 restava una nota per ogni partita.
        static void TogliVecchieNote()
        {
            try
            {
                string cartella = Path.Combine(Cartella, "note");
                if (!Directory.Exists(cartella)) return;
                foreach (string f in Directory.GetFiles(cartella, "partita-*.txt")) File.Delete(f);
            }
            catch (Exception e) { Registro.LogError("vecchie note: " + e.Message); }
        }
    }

    // Unico componente registrato nel gioco: passa solo il battito al Regista.
    public class Lettore : UnityEngine.MonoBehaviour
    {
        public Lettore(IntPtr ptr) : base(ptr) { }

        void Update() { Regista.Battito(); }
    }

    internal class Rete
    {
        public string Nome = "", Minuto = "", Assist = "";
        public bool Casa, Autogol, Rigore;
        public int Istante;
        // Riferimenti del gioco, per aprire le pagine: assenti finche' la partita non e' archiviata.
        public TypedValue Chi, ChiAssist;
    }

    internal class Cartellino
    {
        public string Nome = "", Minuto = "";
        public bool Casa, Rosso;
        public TypedValue Chi;
    }

    internal class Segnale
    {
        public string Tipo;
        public int Istante, Giocatore;
        public bool Casa;
    }

    internal class Partita
    {
        public int GolCasa, GolOspiti, Minuto, UltimoIstante = -1;
        public string Competizione = "", Colore = "", Migliore = "", Voto = "", Ruolo = "", SquadraMigliore = "", Casa = "", Ospiti = "", SiglaCasa = "", SiglaOspiti = "";
        public UnityEngine.Color ColoreCasa = new UnityEngine.Color(0.8f, 0.8f, 0.8f, 1f);
        public UnityEngine.Color ColoreOspiti = new UnityEngine.Color(0.8f, 0.8f, 0.8f, 1f);
        public long IdCasa, IdOspiti, IdComp, IdMigliore, ClubMigliore;
        public TypedValue ChiCasa, ChiOspiti, ChiMigliore;
        // -1: la partita non e' andata ai rigori, o non ha un doppio confronto.
        public int RigoriCasa = -1, RigoriOspiti = -1, SommaCasa = -1, SommaOspiti = -1;
        public bool Iniziata, Conclusa, MarcatoriSicuri, NomiPieni;
        public List<Rete> Reti = new List<Rete>();
        public List<Cartellino> Cartellini = new List<Cartellino>();
        public Dictionary<int, bool> DiCasa = new Dictionary<int, bool>();
        public Dictionary<int, string> Giocatori = new Dictionary<int, string>();
        public Dictionary<string, int> Coppie = new Dictionary<string, int>();
        public StringBuilder Diario = new StringBuilder();
        // Scarto tra il tempo interno e l'orologio, per ogni frazione di gioco.
        public List<int> Scarti = new List<int> { 0 };
        public int ScartoInProva = int.MinValue;

        public string NomeCasa { get { return Casa.Length > 0 ? Casa : SiglaCasa.Length > 0 ? SiglaCasa : "Home"; } }
        public string NomeOspiti { get { return Ospiti.Length > 0 ? Ospiti : SiglaOspiti.Length > 0 ? SiglaOspiti : "Away"; } }

        // Righe piccole sotto il punteggio.
        public List<string> Note()
        {
            List<string> n = new List<string>();
            if (RigoriCasa >= 0) n.Add(RigoriCasa + " - " + RigoriOspiti + " on penalties");
            if (SommaCasa >= 0) n.Add("Agg. " + SommaCasa + " - " + SommaOspiti);
            return n;
        }

        // Tutto cio' che si conosce solo dopo che il gioco ha archiviato la partita.
        public void Prendi(Partita q)
        {
            if (q.IdComp != 0) IdComp = q.IdComp;
            if (q.Competizione.Length > 0) Competizione = q.Competizione;
            if (q.Colore.Length > 0) Colore = q.Colore;
            Migliore = q.Migliore; Voto = q.Voto; Ruolo = q.Ruolo; IdMigliore = q.IdMigliore; SquadraMigliore = q.SquadraMigliore; ClubMigliore = q.ClubMigliore;
            RigoriCasa = q.RigoriCasa; RigoriOspiti = q.RigoriOspiti;
            SommaCasa = q.SommaCasa; SommaOspiti = q.SommaOspiti;
            ChiCasa = q.ChiCasa; ChiOspiti = q.ChiOspiti; ChiMigliore = q.ChiMigliore;
        }

        public string Riassunto()
        {
            StringBuilder t = new StringBuilder();
            t.Append(NomeCasa + "|" + GolCasa + "|" + GolOspiti + "|" + NomeOspiti + "|" + MarcatoriSicuri);
            foreach (Rete r in Reti) t.Append("|" + r.Minuto + r.Nome + r.Casa + r.Autogol + r.Rigore);
            foreach (Cartellino c in Cartellini) t.Append("|" + c.Minuto + c.Nome + c.Rosso);
            return t.ToString();
        }
    }

    internal static class Regista
    {
        const int AttesaMassima = 10000;
        const int RifinituraMassima = 90000;

        static bool nuova, daMostrare, daRifinire;
        static int prossimoGiro = Environment.TickCount, prossimaRicerca = prossimoGiro, prossimiNomi = prossimoGiro;
        static int prossimaRifinitura, fine;
        static MatchPlaybackController controllo;
        static Partita partita;
        static Card card;
        static string ultimoErrore = "";

        internal static void Battito()
        {
            try
            {
                int ora = Environment.TickCount;
                Carriera.Battito(ora);
                if (card != null) card.Battito(ora);
                Istantaneo.Battito(ora);
                Condivisione.Battito(ora);
                Volti.Battito(ora);
                Avviso.Battito(ora);
                if (ora - prossimoGiro < 0) return;
                prossimoGiro = ora + 1000;
                Giro(ora);
            }
            catch (Exception e) { Errore("battito", e); }
        }

        internal static void Errore(string dove, Exception e)
        {
            string t = dove + ": " + e.GetType().Name + " " + e.Message;
            if (t == ultimoErrore) return;
            ultimoErrore = t;
            Plugin.Registro.LogError(t + "\n" + e.StackTrace);
        }

        static void Giro(int ora)
        {
            if (card != null) card.Aggancia();

            // Riferimento presente ma oggetto distrutto dal gioco.
            if (!ReferenceEquals(controllo, null) && controllo == null)
            {
                controllo = null;
                if (partita != null && partita.Iniziata && !partita.Conclusa)
                {
                    if (partita.Minuto >= 90) Concludi(ora);
                    else Istantaneo.Avvia("partita lasciata al minuto " + partita.Minuto, partita.IdCasa, partita.IdOspiti);
                }
                if (daMostrare) Mostra();
                daRifinire = false;
            }
            if (controllo == null)
            {
                if (ora - prossimaRicerca < 0) return;
                prossimaRicerca = ora + 3000;
                controllo = Cerca();
                if (controllo == null) return;
                nuova = true;
            }

            if (controllo.IsPastMatch || controllo.IsPkmReplay) return;
            Match match = controllo.Match;
            if (match == null || !controllo.MatchKickedOff) return;

            if (nuova || partita == null)
            {
                partita = new Partita();
                nuova = false;
                Istantaneo.Annulla();
                daMostrare = false;
                daRifinire = false;
                if (card != null) { card.Elimina(); card = null; }
            }

            if (partita.Conclusa)
            {
                if (daRifinire) Rifinisci(ora);
                return;
            }

            LeggiFotogramma(partita, match);
            if (partita.Giocatori.Count == 0)
            {
                LeggiFormazioni(partita, controllo);
                Loghi.Cerca(partita.IdCasa, partita.IdOspiti);
            }
            if (ora - prossimiNomi >= 0) { prossimiNomi = ora + 15000; LeggiNomiSquadre(partita); LeggiFine(partita, controllo); }
            if (controllo.IsFinished) Concludi(ora);
        }

        static void Concludi(int ora)
        {
            Istantaneo.Annulla();
            partita.Conclusa = true;
            fine = ora;
            daMostrare = true;
            daRifinire = true;
            prossimaRifinitura = ora;
            // Assist e cartellini completi arrivano quando il gioco archivia la partita.
            Istantaneo.Avvia("eventi completi", partita.IdCasa, partita.IdOspiti, true);
            if (controllo == null) return;
            partita.MarcatoriSicuri = false;
            Rifinisci(ora);
        }

        // Dopo il fischio i dati arrivano poco alla volta: si rilegge finche' sono completi.
        static void Rifinisci(int ora)
        {
            if (ora - prossimaRifinitura < 0) return;
            prossimaRifinitura = ora + 2000;
            string prima = partita.Riassunto();
            if (!partita.MarcatoriSicuri) LeggiFine(partita, controllo);
            if (!partita.NomiPieni) LeggiNomiSquadre(partita);
            bool completa = partita.MarcatoriSicuri && partita.NomiPieni;

            if (daMostrare && (completa || ora - fine >= AttesaMassima)) Mostra();
            else if (!daMostrare && card != null && prima != partita.Riassunto())
            {
                card.Aggiorna();
                Salva(partita);
            }
            if (!daMostrare && (completa || ora - fine >= RifinituraMassima)) daRifinire = false;
        }

        internal static Partita InCorso
        {
            get { return !nuova && controllo != null && partita != null && partita.Iniziata && !partita.Conclusa ? partita : null; }
        }

        // Risultato istantaneo: la partita arriva gia' completa dai dati del gioco.
        internal static void MostraPronta(Partita p)
        {
            daRifinire = false;
            partita = p;
            Mostra();
        }

        // La partita e' stata giocata: i dati archiviati completano la card gia' mostrata.
        internal static void Completa(Partita q)
        {
            if (partita == null || !partita.Conclusa || partita.IdCasa != q.IdCasa || partita.IdOspiti != q.IdOspiti) return;
            partita.Casa = q.Casa;
            partita.Ospiti = q.Ospiti;
            partita.NomiPieni = true;
            partita.GolCasa = q.GolCasa;
            partita.GolOspiti = q.GolOspiti;
            partita.Reti = q.Reti;
            if (q.Cartellini.Count > 0) partita.Cartellini = q.Cartellini;
            partita.Prendi(q);
            partita.MarcatoriSicuri = true;
            partita.Diario.Append(q.Diario.ToString());
            daRifinire = false;
            if (daMostrare) { Mostra(); return; }
            Loghi.Cerca(partita.IdCasa, partita.IdOspiti, -partita.IdComp, Loghi.Volto(partita.IdMigliore));
            if (card != null) card.Aggiorna();
            Salva(partita);
        }

        internal static bool InPartita { get { return controllo != null; } }

        internal static bool GiaMostrata(Partita q)
        {
            return card != null && partita != null && partita.Conclusa && partita.IdCasa == q.IdCasa && partita.IdOspiti == q.IdOspiti
                && partita.GolCasa == q.GolCasa && partita.GolOspiti == q.GolOspiti;
        }

        // Un'altra carriera, o il menu principale: non resta niente di quella di prima.
        internal static void Azzera(string motivo)
        {
            Plugin.Registro.LogInfo("Ricomincio da zero: " + motivo);
            TogliCard();
            partita = null;
            controllo = null;
            nuova = false;
            Condivisione.Spegni();
            Istantaneo.Azzera();
        }

        internal static void TogliCard()
        {
            daMostrare = false;
            daRifinire = false;
            if (card != null) card.Elimina();
            card = null;
        }

        static void Mostra()
        {
            daMostrare = false;
            if (card != null) card.Elimina();
            if (partita.IdComp == 0) Lettura.Competizione(partita);
            Loghi.Cerca(partita.IdCasa, partita.IdOspiti, -partita.IdComp, Loghi.Volto(partita.IdMigliore));
            card = new Card(partita);
            card.Apri();
            Salva(partita);
            Plugin.Registro.LogInfo("Card: " + partita.NomeCasa + " " + partita.GolCasa + "-" + partita.GolOspiti + " " + partita.NomeOspiti);
        }

        static MatchPlaybackController Cerca()
        {
            var trovati = UnityEngine.Resources.FindObjectsOfTypeAll(Tipo<MatchPlaybackController>());
            if (trovati == null) return null;
            for (int i = 0; i < trovati.Length; i++)
            {
                UnityEngine.Object o = trovati[i];
                if (o == null) continue;
                MatchPlaybackController c = o.TryCast<MatchPlaybackController>();
                if (c != null && c.Match != null && c.Setup != null) return c;
            }
            return null;
        }

        internal static Il2CppSystem.Type Tipo<T>()
        {
            return Il2CppSystem.Type.internal_from_handle(IL2CPP.il2cpp_class_get_type(Il2CppClassPointerStore<T>.NativeClassPtr));
        }

        static readonly int[] Inizi = { 0, 45, 90, 105 };
        static readonly int[] Fini = { 45, 90, 105, 120 };
        const int IstantiAlSecondo = 4;

        static void LeggiFotogramma(Partita p, Match match)
        {
            MatchFrame f = match.m_matchFrame;
            if (f == null) return;
            p.Iniziata = true;
            int istante = f.CurrentTimeSlice;
            // Durante i replay il tempo torna indietro: conta solo il punto piu' avanti.
            if (istante < p.UltimoIstante) return;
            p.UltimoIstante = istante;
            p.GolCasa = f.HomeGoals;
            p.GolOspiti = f.AwayGoals;
            p.Minuto = f.ClockMinutes;
            int secondi = f.ClockMinutes * 60 + f.ClockSeconds;
            // Il recupero allunga il tempo interno: alla ripresa lo scarto fa un salto e poi resta fisso.
            int scarto = istante - secondi * IstantiAlSecondo;
            if (p.Scarti.Count < 4 && scarto > p.Scarti[p.Scarti.Count - 1] + 40 && secondi >= Inizi[p.Scarti.Count] * 60)
            {
                if (p.ScartoInProva != int.MinValue && Math.Abs(scarto - p.ScartoInProva) <= 8) p.Scarti.Add(scarto);
                p.ScartoInProva = scarto;
            }
        }

        static string MinutoDi(Partita p, int istante)
        {
            for (int k = p.Scarti.Count - 1; k >= 0; k--)
            {
                int secondi = (istante - p.Scarti[k]) / IstantiAlSecondo;
                if (k > 0 && secondi < Inizi[k] * 60) continue;
                int m = secondi / 60 + 1;
                int f = k;
                while (f < 3 && m > Fini[f] + 20) f++;
                return m > Fini[f] ? Fini[f] + "+" + (m - Fini[f]) : m.ToString();
            }
            return "";
        }

        static void LeggiFormazioni(Partita p, MatchPlaybackController c)
        {
            try
            {
                MatchSetup s = c.Setup;
                if (s == null) return;
                MatchEnvironmentSetup a = s.Environment;
                p.ColoreCasa = a.homeTeamKit.titleBackgroundColor;
                p.ColoreOspiti = a.awayTeamKit.titleBackgroundColor;
                p.IdCasa = a.homeTeamKit.teamID;
                p.IdOspiti = a.awayTeamKit.teamID;

                var persone = s.Entities;
                if (persone == null) return;
                for (int i = 0; i < persone.Length; i++)
                {
                    MatchEntitySetup x = persone[i];
                    if (x.kind.ToString() != "Player") continue;
                    string nome = x.shirtName;
                    string esteso = x.billboardName;
                    p.Diario.AppendLine("giocatore " + x.uniqueID + " squadra " + x.teamIndex + " | " + nome + " | " + esteso);
                    if (string.IsNullOrEmpty(esteso)) esteso = nome;
                    if (!string.IsNullOrEmpty(esteso)) p.Giocatori[x.uniqueID] = esteso;
                    p.DiCasa[x.uniqueID] = x.teamIndex.ToString() == "0";
                }
            }
            catch (Exception e) { Errore("formazioni", e); }
        }

        static void LeggiFine(Partita p, MatchPlaybackController c)
        {
            try
            {
                Match match = c.Match;
                if (match == null) return;
                LeggiFotogramma(p, match);
                p.Diario.Length = 0;
                LeggiFormazioni(p, c);
                Loghi.Cerca(p.IdCasa, p.IdOspiti);

                var eventi = match.m_commentaryEvents;
                if (eventi == null) return;
                List<Segnale> segnali = new List<Segnale>();
                p.Cartellini.Clear();
                for (int i = 0; i < eventi.Count; i++)
                {
                    MatchCommentaryEvent ev = eventi[i];
                    if (ev == null) continue;
                    string tipo = ev.CommentaryEventID.ToString();
                    if (LeggiCartellino(p, ev, tipo)) continue;
                    bool gol = ev.IncidentImportance.ToString() == "Goals";
                    bool utile = gol || tipo.Contains("OwnGoal") || tipo.Contains("ScoredPenalty");
                    if (!utile && !tipo.Contains("Disallow") && !tipo.Contains("Illegal")) continue;
                    Segnale s = new Segnale();
                    s.Tipo = tipo;
                    s.Istante = ev.TimeSlice;
                    s.Casa = ev.Team.ToString() == "Home";
                    var ids = ev.PlayerUniqueIDs;
                    s.Giocatore = ids != null && ids.Length > 0 ? ids[0] : -1;
                    p.Diario.AppendLine("evento " + s.Istante + " min " + MinutoDi(p, s.Istante) + " | " + tipo + " | "
                        + (s.Casa ? "casa" : "ospiti") + " | id " + s.Giocatore);
                    if (utile) segnali.Add(s);
                }
                Abbina(p, segnali);
            }
            catch (Exception e) { p.MarcatoriSicuri = false; Errore("marcatori", e); }
        }

        static bool LeggiCartellino(Partita p, MatchCommentaryEvent ev, string tipo)
        {
            bool rosso = tipo.StartsWith("EventSentOff") || tipo.StartsWith("EventSecondYellowCard");
            if (!rosso && tipo != "EventYellowCard" && tipo != "EventBookedForPersistentFouling" && tipo != "EventBookedForAbusingOfficial") return false;
            var ids = ev.PlayerUniqueIDs;
            int id = ids != null && ids.Length > 0 ? ids[0] : -1;
            p.Diario.AppendLine("cartellino " + ev.TimeSlice + " | " + tipo + " | id " + id);
            if (!p.Giocatori.ContainsKey(id)) return true;
            string nome = p.Giocatori[id];
            foreach (Cartellino x in p.Cartellini) if (x.Nome == nome && x.Rosso == rosso) return true;
            Cartellino c = new Cartellino();
            c.Nome = nome;
            c.Minuto = MinutoDi(p, ev.TimeSlice);
            c.Casa = p.DiCasa[id];
            c.Rosso = rosso;
            p.Cartellini.Add(c);
            return true;
        }

        // "EventGoalScored" indica quando e per chi vale il gol, ma a volte arriva senza nome:
        // il marcatore si prende dagli altri segnali dello stesso momento.
        static void Abbina(Partita p, List<Segnale> segnali)
        {
            const int Vicino = 60 * IstantiAlSecondo;
            p.Reti.Clear();
            List<Segnale> gol = new List<Segnale>();
            foreach (Segnale s in segnali)
            {
                if (s.Tipo != "EventGoalScored") continue;
                bool doppio = false;
                foreach (Segnale g in gol) if (g.Istante == s.Istante && g.Casa == s.Casa) doppio = true;
                if (!doppio) gol.Add(s);
            }
            foreach (Segnale g in gol)
            {
                Rete r = new Rete();
                r.Istante = g.Istante;
                r.Casa = g.Casa;
                r.Minuto = MinutoDi(p, g.Istante);
                Segnale migliore = null;
                foreach (Segnale s in segnali)
                {
                    int distanza = Math.Abs(s.Istante - g.Istante);
                    if (distanza > Vicino || PiuVicino(gol, s) != g) continue;
                    if (s.Tipo.Contains("OwnGoal")) { r.Autogol = true; }
                    if (s.Tipo.Contains("ScoredPenalty")) r.Rigore = true;
                }
                foreach (Segnale s in segnali)
                {
                    int distanza = Math.Abs(s.Istante - g.Istante);
                    if (distanza > Vicino || PiuVicino(gol, s) != g || !p.Giocatori.ContainsKey(s.Giocatore)) continue;
                    if (r.Autogol != s.Tipo.Contains("OwnGoal")) continue;
                    if (migliore == null || distanza < Math.Abs(migliore.Istante - g.Istante)) migliore = s;
                }
                if (migliore != null) r.Nome = p.Giocatori[migliore.Giocatore];
                if (r.Autogol) r.Rigore = false;
                p.Reti.Add(r);
            }

            // I marcatori valgono solo se il loro numero coincide con il punteggio.
            int casa = 0;
            bool nomi = true;
            foreach (Rete r in p.Reti)
            {
                if (r.Casa) casa++;
                if (r.Nome.Length == 0) nomi = false;
            }
            p.MarcatoriSicuri = nomi && casa == p.GolCasa && p.Reti.Count - casa == p.GolOspiti;
        }

        static Segnale PiuVicino(List<Segnale> gol, Segnale s)
        {
            Segnale scelto = null;
            foreach (Segnale g in gol)
                if (scelto == null || Math.Abs(g.Istante - s.Istante) < Math.Abs(scelto.Istante - s.Istante)) scelto = g;
            return scelto;
        }

        // Sigle dal tabellone in alto, nomi completi dalla schermata finale.
        static void LeggiNomiSquadre(Partita p)
        {
            try
            {
                List<Testo> testi = Schermo.Leggi();
                foreach (Testo t in testi)
                {
                    if (t.Percorso.EndsWith("ClubHomeTeamText")) p.SiglaCasa = t.Valore.Trim();
                    if (t.Percorso.EndsWith("ClubAwayTeamText")) p.SiglaOspiti = t.Valore.Trim();
                }
                foreach (Testo t in testi)
                    if (t.Percorso.Contains("MatchResult") && Unito.IsMatch(t.Valore)) NomiCompleti(p, testi, t);

                if (p.SiglaCasa.Length > 0 && p.SiglaOspiti.Length > 0) return;
                for (int i = 0; i < testi.Count; i++) CercaPunteggio(p, testi, i);
                int massimo = 0;
                foreach (KeyValuePair<string, int> k in p.Coppie)
                {
                    if (k.Value <= massimo) continue;
                    massimo = k.Value;
                    string[] n = k.Key.Split('\t');
                    p.SiglaCasa = n[0];
                    p.SiglaOspiti = n[1];
                }
            }
            catch (Exception e) { Errore("nomi squadre", e); }
        }

        static void NomiCompleti(Partita p, List<Testo> testi, Testo punti)
        {
            Testo casa = null, ospiti = null;
            foreach (Testo t in testi)
            {
                if (!t.Percorso.EndsWith("ClubName") || !StessaRiga(t, punti)) continue;
                if (t.X + t.L <= punti.X + 2) { if (casa == null || t.X > casa.X) casa = t; }
                else if (t.X >= punti.X + punti.L - 2) { if (ospiti == null || t.X < ospiti.X) ospiti = t; }
            }
            if (casa == null || ospiti == null) return;
            p.Casa = casa.Valore.Trim();
            p.Ospiti = ospiti.Valore.Trim();
            p.NomiPieni = p.Casa.Length > 0 && p.Ospiti.Length > 0;
        }

        static readonly System.Text.RegularExpressions.Regex Unito = new System.Text.RegularExpressions.Regex(@"^\s*(\d{1,2})\s*[-\u2013:]\s*(\d{1,2})\s*$");

        static void CercaPunteggio(Partita p, List<Testo> testi, int i)
        {
            Testo a = testi[i];
            System.Text.RegularExpressions.Match m = Unito.Match(a.Valore);
            if (m.Success)
            {
                if (int.Parse(m.Groups[1].Value) == p.GolCasa && int.Parse(m.Groups[2].Value) == p.GolOspiti) Vota(p, testi, a, a);
                return;
            }
            if (a.Valore.Trim() != p.GolCasa.ToString()) return;
            foreach (Testo b in testi)
            {
                if (b == a || b.Valore.Trim() != p.GolOspiti.ToString()) continue;
                float distanza = b.X - (a.X + a.L);
                if (distanza < 0 || distanza > 200 || !StessaRiga(a, b)) continue;
                Vota(p, testi, a, b);
            }
        }

        static bool StessaRiga(Testo a, Testo b)
        {
            return Math.Abs((a.Y + a.A / 2) - (b.Y + b.A / 2)) < Math.Max(a.A, b.A) / 2;
        }

        static void Vota(Partita p, List<Testo> testi, Testo sinistra, Testo destra)
        {
            Testo casa = null, ospiti = null;
            foreach (Testo t in testi)
            {
                if (!SembraNome(t.Valore)) continue;
                if (StessaRiga(t, sinistra) && t.X + t.L <= sinistra.X + 2 && sinistra.X - (t.X + t.L) < 400)
                    if (casa == null || t.X + t.L > casa.X + casa.L) casa = t;
                if (StessaRiga(t, destra) && t.X >= destra.X + destra.L - 2 && t.X - (destra.X + destra.L) < 400)
                    if (ospiti == null || t.X < ospiti.X) ospiti = t;
            }
            if (casa == null || ospiti == null || casa.Valore == ospiti.Valore) return;
            string chiave = casa.Valore.Trim() + "\t" + ospiti.Valore.Trim();
            int voti;
            p.Coppie.TryGetValue(chiave, out voti);
            p.Coppie[chiave] = voti + 1;
        }

        static bool SembraNome(string s)
        {
            s = s.Trim();
            if (s.Length < 3 || s.Length > 40 || s.IndexOf('\n') >= 0) return false;
            int lettere = 0;
            foreach (char c in s)
            {
                if (char.IsLetter(c)) lettere++;
                if (c == ':' || c == '%' || c == '<') return false;
            }
            return lettere >= 3;
        }

        // Una sola nota di controllo, riscritta a ogni partita.
        internal static void Salva(Partita p)
        {
            try
            {
                StringBuilder t = new StringBuilder();
                t.AppendLine("Social90FM " + Plugin.Versione + " - " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                t.AppendLine(p.NomeCasa + " " + p.GolCasa + "-" + p.GolOspiti + " " + p.NomeOspiti + " | sigle " + p.SiglaCasa + "/" + p.SiglaOspiti
                    + " | id " + p.IdCasa + "/" + p.IdOspiti + " | marcatori: " + (p.MarcatoriSicuri ? "si" : "no") + " | nomi: " + (p.NomiPieni ? "si" : "no"));
                t.AppendLine("loghi: " + Loghi.Stato(p.IdCasa) + " / " + Loghi.Stato(p.IdOspiti) + " | competizione " + p.IdComp + " " + p.Competizione + ": " + Loghi.Stato(-p.IdComp)
                    + " | volto " + p.IdMigliore + ": " + Loghi.Stato(Loghi.Volto(p.IdMigliore)));
                t.Append("scarti:");
                foreach (int x in p.Scarti) t.Append(" " + x);
                t.AppendLine();
                foreach (Rete r in p.Reti)
                    t.AppendLine("rete " + r.Minuto + "' " + r.Nome + (r.Casa ? " casa" : " ospiti") + (r.Autogol ? " autogol" : "") + (r.Rigore ? " rigore" : "") + (r.Assist.Length > 0 ? " assist " + r.Assist : ""));
                foreach (Cartellino c in p.Cartellini)
                    t.AppendLine((c.Rosso ? "rosso " : "giallo ") + c.Minuto + "' " + c.Nome + (c.Casa ? " casa" : " ospiti"));
                t.Append(p.Diario.ToString());
                if (!p.NomiPieni && p.Iniziata)
                {
                    t.AppendLine("--- testi sullo schermo");
                    foreach (Testo x in Schermo.Leggi())
                        t.AppendLine((int)x.X + ";" + (int)x.Y + ";" + (int)x.L + ";" + (int)x.A + " | " + x.Percorso + " | " + x.Valore.Replace("\n", " "));
                }
                string cartella = Path.Combine(Plugin.Cartella, "note");
                Directory.CreateDirectory(cartella);
                File.WriteAllText(Path.Combine(cartella, "ultima-partita.txt"), t.ToString(), new UTF8Encoding(true));
            }
            catch (Exception e) { Errore("nota", e); }
        }
    }

    // Con il risultato istantaneo la partita non passa dallo schermo.
    // Si chiede al gioco l'ultima partita della squadra e si aspetta che cambi.
    internal static class Istantaneo
    {
        const int Limite = 120000;
        const int LimiteCompleta = 1800000;
        const int AttesaMarcatori = 8000;

        static FM.UI.ContinueManagerModule modulo;
        static bool inCorso, attesa, completa;
        static int prossimaRicerca = Environment.TickCount, prossimaLettura = prossimaRicerca, inizio, trovata;
        static long casaAttesa, ospitiAttesi, baseCasa, baseOspiti;
        static string firmaBase = "", ultimoStato = "";
        static Lettura lettura;

        internal static bool InCorso { get { return inCorso; } }

        internal static void Annulla() { attesa = false; }

        internal static void Azzera()
        {
            if (lettura != null) lettura.Abbandona();
            lettura = null;
            attesa = false;
            completa = false;
            firmaBase = "";
            baseCasa = 0;
            baseOspiti = 0;
            prossimaLettura = Environment.TickCount + 1000;
            Lettura.Dimentica();
        }

        static void Base(Lettura l)
        {
            firmaBase = l.Firma;
            baseCasa = l.Esito.IdCasa;
            baseOspiti = l.Esito.IdOspiti;
        }

        // Due partite di fila della stessa squadra hanno sempre un club in comune; se si cambia panchina no.
        static bool StessaSquadra(Partita p)
        {
            return p.IdCasa == baseCasa || p.IdCasa == baseOspiti || p.IdOspiti == baseCasa || p.IdOspiti == baseOspiti;
        }

        internal static void Avvia(string motivo, long casa, long ospiti)
        {
            Avvia(motivo, casa, ospiti, false);
        }

        // "soloCompleta": la card c'e' gia', servono gli eventi archiviati.
        internal static void Avvia(string motivo, long casa, long ospiti, bool soloCompleta)
        {
            completa = soloCompleta;
            Plugin.Registro.LogInfo("Aspetto il risultato: " + motivo);
            attesa = true;
            inizio = Environment.TickCount;
            prossimaLettura = inizio + 500;
            trovata = 0;
            casaAttesa = casa;
            ospitiAttesi = ospiti;
        }

        internal static void Battito(int ora)
        {
            Pulsante(ora);
            if (lettura != null)
            {
                if (!lettura.Avanza(ora)) return;
                Lettura finita = lettura;
                lettura = null;
                Valuta(finita, ora);
                return;
            }
            if (inCorso || ora - prossimaLettura < 0) return;
            prossimaLettura = ora + (!attesa ? (firmaBase.Length == 0 ? 2000 : 5000) : completa ? 5000 : 1500);
            lettura = new Lettura(attesa);
        }

        // Il pulsante prima della partita si riconosce dal calcolo in corso.
        static void Pulsante(int ora)
        {
            if (modulo == null)
            {
                if (ora - prossimaRicerca < 0) return;
                prossimaRicerca = ora + 5000;
                modulo = Trova();
                if (modulo == null) return;
            }
            bool adesso = modulo.m_isProcessingInstantResult;
            if (adesso && !inCorso)
            {
                Regista.TogliCard();
                Partita p = Regista.InCorso;
                Avvia("risultato istantaneo", p == null ? 0 : p.IdCasa, p == null ? 0 : p.IdOspiti);
            }
            if (adesso) { inizio = ora; prossimaLettura = ora + 500; }
            inCorso = adesso;
        }

        static FM.UI.ContinueManagerModule Trova()
        {
            var oggetti = UnityEngine.Resources.FindObjectsOfTypeAll(Regista.Tipo<FM.UI.ContinueManagerModule>());
            if (oggetti == null) return null;
            for (int i = 0; i < oggetti.Length; i++)
            {
                if (oggetti[i] == null) continue;
                FM.UI.ContinueManagerModule m = oggetti[i].TryCast<FM.UI.ContinueManagerModule>();
                if (m != null) return m;
            }
            return null;
        }

        static void Valuta(Lettura l, int ora)
        {
            if (l.Stato != ultimoStato)
            {
                ultimoStato = l.Stato;
                Plugin.Registro.LogInfo("Ultima partita: " + l.Stato);
            }
            Partita p = l.Esito;
            bool cambiata = p != null && l.Firma != firmaBase;

            if (!attesa)
            {
                // Riserva: l'ultima partita e' cambiata senza passare dagli altri segnali, per esempio durante una vacanza.
                Partita viva = Regista.InCorso;
                if (cambiata && firmaBase.Length > 0 && StessaSquadra(p)
                    && (viva == null || (viva.IdCasa == p.IdCasa && viva.IdOspiti == p.IdOspiti)))
                {
                    Avvia("nuova partita conclusa", p.IdCasa, p.IdOspiti, Regista.GiaMostrata(p));
                    return;
                }
                if (p != null) Base(l);
                return;
            }

            // Senza un termine di paragone vale solo una partita di oggi.
            bool attesaGiusta = cambiata && (firmaBase.Length > 0 || l.DiOggi) && (casaAttesa == 0 || (casaAttesa == p.IdCasa && ospitiAttesi == p.IdOspiti));
            if (!attesaGiusta)
            {
                if (ora - inizio < (completa ? LimiteCompleta : Limite)) return;
                attesa = false;
                if (completa) return;
                Partita vuota = new Partita();
                vuota.Diario.AppendLine("risultato non trovato | prima: " + firmaBase + " | ora: " + l.Stato);
                Regista.Salva(vuota);
                return;
            }

            if (trovata == 0) trovata = ora;
            if (!l.Completa) return;
            if (!p.MarcatoriSicuri && ora - trovata < AttesaMarcatori) return;
            attesa = false;
            Base(l);
            if (!completa) Regista.MostraPronta(p);
            else if (p.MarcatoriSicuri) Regista.Completa(p);
        }
    }

    // Tiene d'occhio quale carriera e' aperta. Durante un caricamento e nel menu principale il gioco non ha
    // un allenatore attivo; se invece la data torna indietro e' stato ricaricato un salvataggio precedente.
    internal static class Carriera
    {
        const int Vuoto = 2000;
        static readonly string[] Percorsi = { "game.GameCurrentManager", "game.CurrentGameDate" };
        static readonly System.Text.RegularExpressions.Regex Numero = new System.Text.RegularExpressions.Regex("Data1 = ([0-9]+)");
        static BindingSubsystem dati;
        static Bindings.Key[] chiavi;
        static bool aperta, manca;
        internal static bool Aperta { get { return aperta; } }
        static int prossimo = Environment.TickCount, mancaDa, giorno;

        internal static void Battito(int ora)
        {
            if (ora - prossimo < 0) return;
            prossimo = ora + 300;
            if (Presente())
            {
                manca = false;
                aperta = true;
                int oggi = Giorno(Lettura.Scritto(dati, chiavi[1]));
                if (oggi == 0) return;
                if (oggi < giorno) Regista.Azzera("data tornata indietro");
                giorno = oggi;
                return;
            }
            if (!manca) { manca = true; mancaDa = ora; }
            // Mentre una partita si gioca o si calcola i dati possono mancare per un attimo.
            if (!aperta || ora - mancaDa < Vuoto || Regista.InPartita || Istantaneo.InCorso) return;
            aperta = false;
            giorno = 0;
            Regista.Azzera("carriera chiusa");
        }

        static bool Presente()
        {
            BindingSubsystem ora = Lettura.Sistema();
            if (ora == null) { dati = null; return false; }
            if (dati == null || dati.Pointer != ora.Pointer)
            {
                dati = ora;
                chiavi = Lettura.Collega(dati, Percorsi);
            }
            TypedValue v = dati.Get(ref chiavi[0]);
            if (v == null || v.IsNull) return false;
            Il2CppSystem.Type t = v.DataType;
            return t != null && !t.FullName.EndsWith("NullReference");
        }

        // Il gioco conta le date in 256esimi di giorno.
        internal static int Giorno(string data)
        {
            var m = Numero.Match(data);
            long n;
            return m.Success && long.TryParse(m.Groups[1].Value, out n) ? (int)(n >> 8) : 0;
        }
    }

    // Una lettura dell'ultima partita: apre i dati, aspetta che arrivino e li richiude.
    internal class Lettura
    {
        static readonly string[] Radici = { "game.GameCurrentManager.Team.LastFixture", "game.GameCurrentManagerClubTeam.LastFixture" };
        // Letti solo per scrivere nel registro dove si interrompe il percorso.
        static readonly string[] Tappe =
        {
            "game.CurrentGameDate", "game.GameCurrentManager", "game.GameCurrentManager.Team",
            "game.GameCurrentManager.Team.LastFixture", "game.GameCurrentManagerClubTeam",
            "game.GameCurrentManagerClubTeam.LastFixture"
        };
        // Servono al gioco per scegliere il volto da mostrare.
        static readonly string[] CampiGioco = { "game.UsesPregeneratedNewgenPortraits", "game.CurrentGameDay" };
        static readonly string[] Campi =
        {
            "HomeTeam.Name", "AwayTeam.Name", "HomeTeam.Club.UniqueId", "AwayTeam.Club.UniqueId",
            "HomeScore", "AwayScore", "FixtureDate", "HasFinalResult", "GoalscorersString",
            "HomeEventInfos", "AwayEventInfos",
            // Il testo dei marcatori riguarda solo la squadra da cui si parte: serve quello di entrambe.
            "HomeTeam.LastFixture.GoalscorersString", "AwayTeam.LastFixture.GoalscorersString",
            "HomeTeam.LastFixture.FixtureDate", "AwayTeam.LastFixture.FixtureDate",
            "Incidents", "Competition.UniqueId", "Competition.Name", "HomeEventInfosLong", "AwayEventInfosLong",
            "IsSecondLeg", "AggregateHomeScore", "AggregateAwayScore", "Competition.PrimaryColor",
            "PlayerOfTheMatch.UniqueId", "PlayerOfTheMatch.Name", "PlayerOfTheMatchRating", "PlayerOfTheMatch.Team.Name",
            "Result", "ResultType", "HomeTeamWon", "AwayTeamWon",
            "Competition.SecondaryColor", "Competition.TertiaryColor",
            "HomeTeam", "HomeTeam.Club", "AwayTeam", "AwayTeam.Club", "PlayerOfTheMatch", "PlayerOfTheMatch.Team.Club.UniqueId",
            "PlayerOfTheMatch.PositionCombinedString", "PlayerOfTheMatch.Regenerated", "PlayerOfTheMatch.IsPersonFemale",
            "PlayerOfTheMatch.NewgenAppearanceDescription", "PlayerOfTheMatch.NewgenOfflineAppearanceDescription"
        };
        static readonly string[] CampiEvento = 
        {
            "Player.Name", "Player.Surname", "Player.Team.Name", "EventType", "TimeString",
            "Player.InitialSurname", "Player2.InitialSurname", "IncidentType", "TeamSelectionIndex", "Player", "Player2", "Player.UniqueId"
        };
        const int EventiCasa = 9, EventiOspiti = 10, TestoCasa = 11, TestoOspiti = 12, DataCasa = 13, DataOspiti = 14,
            Fatti = 15, Competizioni = 16, NomeCompetizione = 17, LungoCasa = 18, LungoOspiti = 19,
            Ritorno = 20, SommaCasa = 21, SommaOspiti = 22, Colore = 23, IdMigliore = 24, NomeMigliore = 25, Voto = 26, SquadraMigliore = 27, Esiti = 28, Colore2 = 32, Colore3 = 33,
            ChiCasa = 34, ChiOspiti = 36, ChiMigliore = 38, SocietaMigliore = 39, Ruolo = 40, Rigenerato = 41, Donna = 42, Aspetto = 43, AspettoPronto = 44;
        static readonly string[] CampiProssima = { "HomeTeam.Club.UniqueId", "AwayTeam.Club.UniqueId", "Competition.UniqueId", "Competition.Name",
            "Competition.PrimaryColor", "Competition.SecondaryColor", "Competition.TertiaryColor" };
        static readonly Dictionary<string, string[]> competizioni = new Dictionary<string, string[]>();

        static readonly System.Text.RegularExpressions.Regex Collegamento =
            new System.Text.RegularExpressions.Regex("\u0001[^\u0001\u0002]*\u0002");
        static readonly System.Text.RegularExpressions.Regex Gol =
            new System.Text.RegularExpressions.Regex("^(?<nome>.*?)\\s*(?<minuto>[0-9]+(?:\\s*\\+\\s*[0-9]+)?)\\s*['\u2019]?(?<nota>.*)$");

        static readonly System.Text.RegularExpressions.Regex Minuto =
            new System.Text.RegularExpressions.Regex("[0-9]+(?:\\s*\\+\\s*[0-9]+)?");

        static BindingSubsystem dati;
        // Tenuti vivi qui perche' il gioco non li vede.
        static readonly Action<Bindings.Key, TypedValue> vuoto = delegate(Bindings.Key k, TypedValue v) { };
        static Bindings.ValueChangedCallback richiamo;

        class Evento
        {
            public int Lista;
            public Bindings.Key Nodo;
            public Bindings.Key[] Chiavi;
            public string Nome, Squadra, Minuto, Assist, Indice;
            public TypedValue Chi, ChiAssist;
            public int Tipo;
        }

        internal Partita Esito;
        internal string Firma = "", Stato = "nessuna";
        string scrittiCasa = "", scrittiOspiti = "";
        internal bool Completa, DiOggi;

        readonly bool conEventi;
        readonly List<Evento> eventi = new List<Evento>();
        Bindings.Key[] chiavi, prossima, tappe, gioco;
        int fase, radice, da;

        internal Lettura(bool conEventi) { this.conEventi = conEventi; }

        internal static void Dimentica() { competizioni.Clear(); }

        internal void Abbandona()
        {
            try { Chiudi(); } catch (Exception) { }
        }

        // Annotata prima della partita, quando era ancora la prossima in calendario.
        internal static void Competizione(Partita p)
        {
            string[] c;
            if (!competizioni.TryGetValue(p.IdCasa + "/" + p.IdOspiti, out c)) return;
            long.TryParse(c[0], out p.IdComp);
            p.Competizione = c[1];
            p.Colore = c[2];
        }

        // Restituisce true quando ha finito.
        internal bool Avanza(int ora)
        {
            try
            {
                if (fase == 0)
                {
                    // Il gioco puo' ricreare l'archivio: va cercato a ogni lettura.
                    if (radice == 0) dati = Sistema();
                    if (dati == null) { Stato = "archivio dati non trovato"; return true; }
                    if (tappe == null) tappe = Apri("", Tappe);
                    if (gioco == null) gioco = Apri("", CampiGioco);
                    chiavi = Apri(Radici[radice], Campi);
                    prossima = Apri(Radici[radice].Replace("LastFixture", "NextFixture"), CampiProssima);
                    da = ora;
                    fase = 1;
                    return false;
                }
                if (ora - da < 300) return false;
                bool scaduto = ora - da > 4000;
                if (fase == 1)
                {
                    bool base1 = true;
                    for (int i = 0; i < 7; i++) if (Testo(chiavi[i]).Length == 0) base1 = false;
                    bool liste = !conEventi || (Pronto(4, EventiCasa, TestoCasa) && Pronto(5, EventiOspiti, TestoOspiti) && Testo(chiavi[NomeMigliore]).Length > 0 && Testo(chiavi[Voto]).Length > 0);
                    if (!(base1 && liste) && !scaduto) return false;
                    // Ruolo e aspetto si aspettano poco: senza, la card esce lo stesso.
                    if (conEventi && ora - da < 1500 && (Testo(chiavi[Ruolo]).Length == 0
                        || (Vero(chiavi[Rigenerato]) && Valore(chiavi[Aspetto]) == null && Valore(chiavi[AspettoPronto]) == null))) return false;
                    if (!Leggi())
                    {
                        if (radice + 1 >= Radici.Length && Stato == "nessuna") Stato = Percorso();
                        ChiudiPartita();
                        radice++;
                        fase = 0;
                        if (radice < Radici.Length) return false;
                        Chiudi();
                        return true;
                    }
                    if (!conEventi) { Chiudi(); return true; }
                    ChiediVolto(Esito);
                    ApriEventi(chiavi[EventiCasa], 0);
                    ApriEventi(chiavi[EventiOspiti], 1);
                    ApriEventi(chiavi[Fatti], 2);
                    ApriEventi(chiavi[LungoCasa], 3);
                    ApriEventi(chiavi[LungoOspiti], 4);
                    da = ora;
                    fase = 2;
                    return false;
                }
                bool arrivati = true;
                foreach (Evento e in eventi)
                    if (Testo(e.Chiavi[0]).Length == 0 || Testo(e.Chiavi[e.Lista == 2 ? 7 : 3]).Length == 0 || Testo(e.Chiavi[4]).Length == 0) arrivati = false;
                if (!arrivati && !scaduto) return false;
                LeggiEventi();
                LeggiRigori();
                bool lungo = eventi.Exists(delegate(Evento e) { return e.Lista >= 3; });
                if (!DaFatti() && !(lungo && DaInfo(3))) DaInfo(0);
                if (!Esito.MarcatoriSicuri) DaTesto();
                Completa = true;
                Chiudi();
                return true;
            }
            catch (Exception e)
            {
                Regista.Errore("ultima partita", e);
                try { Chiudi(); } catch (Exception) { }
                Esito = null;
                return true;
            }
        }

        internal static BindingSubsystem Sistema()
        {
            var elenco = GameSubsystems.s_subsystems;
            if (elenco == null) return null;
            for (int i = 0; i < elenco.Count; i++)
            {
                ISubsystem s = elenco[i];
                if (s == null) continue;
                BindingSubsystem b = s.TryCast<BindingSubsystem>();
                if (b != null) return b;
            }
            return null;
        }

        // Per chi tiene aperti i propri dati.
        internal static Bindings.Key[] Collega(BindingSubsystem d, string[] percorsi)
        {
            if (richiamo == null) richiamo = vuoto;
            Bindings.Key[] k = new Bindings.Key[percorsi.Length];
            for (int i = 0; i < k.Length; i++) k[i] = Diretto.Collega(d, percorsi[i], richiamo);
            return k;
        }

        internal static string Scritto(BindingSubsystem d, Bindings.Key k)
        {
            TypedValue v = d.Get(ref k);
            string t = v == null || v.IsNull ? null : v.AsString();
            return t ?? "";
        }

        static Bindings.Key[] Apri(string inizio, string[] campi)
        {
            if (richiamo == null) richiamo = vuoto;
            Bindings.Key[] k = new Bindings.Key[campi.Length];
            for (int i = 0; i < campi.Length; i++)
            {
                k[i] = Diretto.Collega(dati, inizio.Length == 0 ? campi[i] : inizio + "." + campi[i], richiamo);
            }
            return k;
        }

        static TypedValue Valore(Bindings.Key k)
        {
            TypedValue v = dati.Get(ref k);
            return v == null || v.IsNull ? null : v;
        }

        static string Testo(Bindings.Key k)
        {
            TypedValue v = Valore(k);
            if (v == null) return "";
            string s = v.AsString();
            return string.IsNullOrEmpty(s) ? "" : Pulito(s);
        }

        // Il gioco scrive i nomi come collegamenti: \u0001 codice \u0002 nome \u0001. Resta solo il nome.
        static string Pulito(string s)
        {
            s = Collegamento.Replace(s, "");
            StringBuilder t = new StringBuilder(s.Length);
            foreach (char c in s) if (!char.IsControl(c)) t.Append(c);
            return Schermo.Stili.Replace(t.ToString(), "").Trim();
        }

        // Una squadra senza gol puo' non avere ne' elenco ne' testo.
        bool Pronto(int punti, int elenco, int testo)
        {
            return Testo(chiavi[punti]) == "0" || (Elenco(chiavi[elenco]) != null && Testo(chiavi[testo]).Length > 0);
        }

        static Il2CppSystem.Collections.Generic.List<TypedValue> Elenco(Bindings.Key k)
        {
            TypedValue v = Valore(k);
            if (v == null) return null;
            Il2CppSystem.Object o = v.Get();
            return o == null ? null : o.TryCast<Il2CppSystem.Collections.Generic.List<TypedValue>>();
        }

        static bool Vero(Bindings.Key k) { return string.Equals(Testo(k), "true", StringComparison.OrdinalIgnoreCase); }

        // Il volto che FM mostra per il migliore in campo: per i giocatori inventati dal gioco lo disegna al momento.
        void ChiediVolto(Partita p)
        {
            if (p.IdMigliore <= 0 || gioco == null) return;
            TypedValue aspetto = Valore(chiavi[Vero(gioco[0]) ? AspettoPronto : Aspetto]) ?? Valore(chiavi[Aspetto]) ?? Valore(chiavi[AspettoPronto]);
            string esito = Volti.Chiedi(p.IdMigliore, Firma, Valore(chiavi[IdMigliore]), Valore(chiavi[Rigenerato]), Valore(chiavi[Donna]), aspetto, Valore(gioco[1]));
            p.Diario.AppendLine("volto di FM: " + esito + " | generato " + Testo(chiavi[Rigenerato]) + " | aspetto " + (aspetto == null ? "manca" : "si"));
        }

        // Copia di un riferimento: resta valida anche quando la lettura chiude i suoi dati.
        static TypedValue Riferimento(Bindings.Key k)
        {
            TypedValue v = Valore(k);
            if (v == null) return null;
            Il2CppSystem.Type t = v.DataType;
            if (t == null || !t.FullName.EndsWith("Reference") || t.FullName.EndsWith("NullReference")) return null;
            return TypedValue.CreateCopyFrom(v);
        }

        static string Genere(Bindings.Key k)
        {
            TypedValue v = Valore(k);
            if (v == null) return "vuoto";
            Il2CppSystem.Type t = v.DataType;
            return t == null ? "senza tipo" : t.FullName;
        }

        string Percorso()
        {
            StringBuilder t = new StringBuilder("nessuna");
            for (int i = 0; i < tappe.Length; i++) t.Append(" | " + Tappe[i] + " = " + Genere(tappe[i]));
            return t.ToString();
        }

        void LeggiProssima()
        {
            string casa = Testo(prossima[0]), ospiti = Testo(prossima[1]);
            string id = Testo(prossima[2]);
            if (casa.Length > 0 && ospiti.Length > 0 && id.Length > 0) competizioni[casa + "/" + ospiti] = new string[] { id, Testo(prossima[3]), Tinta.Scegli(Testo(prossima[4]), Testo(prossima[5]), Testo(prossima[6])) };
        }

        bool Leggi()
        {
            LeggiProssima();
            string[] t = new string[EventiCasa];
            for (int i = 0; i < t.Length; i++) t[i] = Testo(chiavi[i]);
            int a, b;
            if (t[0].Length == 0 || t[1].Length == 0) return false;
            Stato = t[0] + " " + t[4] + "-" + t[5] + " " + t[1] + " | " + t[6] + " | finale " + t[7];
            if (!int.TryParse(t[4], out a) || !int.TryParse(t[5], out b)) return false;
            if (string.Equals(t[7], "false", StringComparison.OrdinalIgnoreCase)) return false;
            Firma = t[0] + "|" + t[1] + "|" + t[6] + "|" + a + "|" + b;

            int giorno = Carriera.Giorno(t[6]);
            DiOggi = giorno > 0 && giorno == Carriera.Giorno(Testo(tappe[0]));

            Partita p = new Partita();
            p.Conclusa = true;
            p.Casa = t[0];
            p.Ospiti = t[1];
            p.NomiPieni = true;
            p.GolCasa = a;
            p.GolOspiti = b;
            long.TryParse(t[2], out p.IdCasa);
            long.TryParse(t[3], out p.IdOspiti);
            long.TryParse(Testo(chiavi[Competizioni]), out p.IdComp);
            p.Competizione = Testo(chiavi[NomeCompetizione]);
            p.Diario.AppendLine("ultima partita: " + Stato + " | codici " + t[2] + "/" + t[3] + " | marcatori " + t[8]);
            LeggiExtra(p);
            // La squadra; se manca, la societa'.
            p.ChiCasa = Riferimento(chiavi[ChiCasa]) ?? Riferimento(chiavi[ChiCasa + 1]);
            p.ChiOspiti = Riferimento(chiavi[ChiOspiti]) ?? Riferimento(chiavi[ChiOspiti + 1]);
            p.ChiMigliore = Riferimento(chiavi[ChiMigliore]);
            p.Diario.AppendLine("pagine: " + Genere(chiavi[ChiCasa]) + " / " + Genere(chiavi[ChiCasa + 1]) + " / " + Genere(chiavi[ChiOspiti]) + " / " + Genere(chiavi[ChiMigliore]));
            string data = t[6];
            if (Testo(chiavi[DataCasa]) == data) scrittiCasa = Testo(chiavi[TestoCasa]);
            if (Testo(chiavi[DataOspiti]) == data) scrittiOspiti = Testo(chiavi[TestoOspiti]);
            p.Diario.AppendLine("testo casa: " + scrittiCasa + " | testo ospiti: " + scrittiOspiti);
            if (conEventi) p.Diario.AppendLine("eventi: " + Genere(chiavi[EventiCasa]) + " / " + Genere(chiavi[EventiOspiti]) + " / " + Genere(chiavi[Fatti]) + " / " + Genere(chiavi[LungoCasa]));
            Esito = p;
            return true;
        }

        void LeggiExtra(Partita p)
        {
            string[] colori = { Testo(chiavi[Colore]), Testo(chiavi[Colore2]), Testo(chiavi[Colore3]) };
            p.Colore = Tinta.Scegli(colori);
            long.TryParse(Testo(chiavi[IdMigliore]), out p.IdMigliore);
            p.Migliore = Testo(chiavi[NomeMigliore]);
            p.Voto = Decimale(Testo(chiavi[Voto]));
            p.Ruolo = Testo(chiavi[Ruolo]).Trim();
            p.SquadraMigliore = Testo(chiavi[SquadraMigliore]);
            // Un giovane aggregato alla prima squadra risulta ancora della sua ("X U20"): si guarda anche la societa'.
            int lato = Lato(p, p.SquadraMigliore);
            long societa;
            if (lato == 0 && p.IdCasa != p.IdOspiti && long.TryParse(Testo(chiavi[SocietaMigliore]), out societa) && societa != 0)
                lato = societa == p.IdCasa ? 1 : societa == p.IdOspiti ? 2 : 0;
            p.ClubMigliore = lato == 1 ? p.IdCasa : lato == 2 ? p.IdOspiti : 0;
            int a, b;
            if (string.Equals(Testo(chiavi[Ritorno]), "true", StringComparison.OrdinalIgnoreCase)
                && int.TryParse(Testo(chiavi[SommaCasa]), out a) && int.TryParse(Testo(chiavi[SommaOspiti]), out b))
            {
                p.SommaCasa = a;
                p.SommaOspiti = b;
            }
            p.Diario.Append("extra: ritorno " + Testo(chiavi[Ritorno]) + " | somma " + Testo(chiavi[SommaCasa]) + "-" + Testo(chiavi[SommaOspiti])
                + " | colori " + string.Join(" ", colori) + " | migliore " + p.IdMigliore + " " + p.Migliore + " (" + p.SquadraMigliore + ") ruolo " + p.Ruolo + " voto " + Testo(chiavi[Voto]) + " | esito");
            for (int i = Esiti; i < Esiti + 4; i++) p.Diario.Append(" " + Testo(chiavi[i]) + ";");
            p.Diario.AppendLine();
        }

        // 1 casa, 2 ospiti, 0 nessuna delle due. "X U20" vale per "X", se l'altra squadra non corrisponde anche lei.
        static int Lato(Partita p, string squadra)
        {
            if (squadra.Length == 0) return 0;
            if (squadra == p.Casa) return 1;
            if (squadra == p.Ospiti) return 2;
            bool casa = p.Casa.Length > 0 && squadra.StartsWith(p.Casa + " ", StringComparison.Ordinal);
            bool ospiti = p.Ospiti.Length > 0 && squadra.StartsWith(p.Ospiti + " ", StringComparison.Ordinal);
            return casa == ospiti ? 0 : casa ? 1 : 2;
        }

        // "7,76" o "7.7600002" diventano "7.76".
        static string Decimale(string t)
        {
            double n;
            if (!double.TryParse(t.Replace(',', '.'), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out n) || n <= 0) return "";
            // Il 10 pieno senza decimali: con quelli coprirebbe logo e QR.
            return n.ToString(n >= 9.995 ? "0" : "0.00", System.Globalization.CultureInfo.InvariantCulture);
        }

        // I rigori finali stanno tra gli eventi: 4 segnato, 5 sbagliato. L'elenco lungo non li raggruppa.
        void LeggiRigori()
        {
            for (int prima = 3; prima >= 0; prima -= 3)
            {
                int casa = 0, ospiti = 0, tutti = 0;
                foreach (Evento e in eventi)
                {
                    if ((e.Lista != prima && e.Lista != prima + 1) || (e.Tipo != 4 && e.Tipo != 5)) continue;
                    int quanti = Minuti(e.Minuto).Count;
                    tutti += quanti;
                    if (e.Tipo == 5) continue;
                    if (e.Lista == prima) casa += quanti; else ospiti += quanti;
                }
                if (tutti == 0) continue;
                Esito.RigoriCasa = casa;
                Esito.RigoriOspiti = ospiti;
                return;
            }
        }

        void ApriEventi(Bindings.Key k, int lista)
        {
            var elenco = Elenco(k);
            if (elenco == null) return;
            for (int i = 0; i < elenco.Count && i < 60; i++)
            {
                TypedValue v = elenco[i];
                if (v == null) continue;
                string nodo = "social90fm.lista" + lista + "x" + i;
                Evento e = new Evento();
                e.Lista = lista;
                e.Nodo = Diretto.Scrivi(dati, nodo, v);
                e.Chiavi = Apri(nodo, CampiEvento);
                eventi.Add(e);
            }
        }

        void Chiudi()
        {
            ChiudiPartita();
            if (dati != null && tappe != null) for (int i = 0; i < tappe.Length; i++) dati.Unbind(ref tappe[i], richiamo);
            tappe = null;
            if (dati != null && gioco != null) for (int i = 0; i < gioco.Length; i++) dati.Unbind(ref gioco[i], richiamo);
            gioco = null;
        }

        void ChiudiPartita()
        {
            if (dati == null) return;
            foreach (Evento e in eventi)
            {
                for (int i = 0; i < e.Chiavi.Length; i++) dati.Unbind(ref e.Chiavi[i], richiamo);
                dati.Remove(ref e.Nodo);
            }
            eventi.Clear();
            if (chiavi != null) for (int i = 0; i < chiavi.Length; i++) dati.Unbind(ref chiavi[i], richiamo);
            chiavi = null;
            if (prossima != null) for (int i = 0; i < prossima.Length; i++) dati.Unbind(ref prossima[i], richiamo);
            prossima = null;
        }

        void LeggiEventi()
        {
            foreach (Evento e in eventi)
            {
                e.Nome = Testo(e.Chiavi[5]);
                if (e.Nome.Length == 0) e.Nome = Breve(Testo(e.Chiavi[0]), Testo(e.Chiavi[1]));
                e.Squadra = Testo(e.Chiavi[2]);
                e.Minuto = Testo(e.Chiavi[4]);
                e.Assist = Testo(e.Chiavi[6]);
                e.Indice = Testo(e.Chiavi[8]);
                e.Chi = Riferimento(e.Chiavi[9]);
                e.ChiAssist = Riferimento(e.Chiavi[10]);
                if (!int.TryParse(Testo(e.Chiavi[e.Lista == 2 ? 7 : 3]), out e.Tipo)) e.Tipo = -1;
                // Se il migliore ha segnato, l'elenco in cui sta dice con chi ha giocato. Gli autogol (1) no.
                long chi;
                if (e.Lista != 2 && e.Tipo >= 0 && e.Tipo != 1 && Esito.IdMigliore != 0 && long.TryParse(Testo(e.Chiavi[11]), out chi) && chi == Esito.IdMigliore)
                    Esito.ClubMigliore = e.Lista == 0 || e.Lista == 3 ? Esito.IdCasa : Esito.IdOspiti;
                Esito.Diario.AppendLine("evento lista " + e.Lista + " | " + e.Minuto + " | tipo " + e.Tipo + " | " + e.Nome + " | " + e.Squadra
                    + " | assist " + e.Assist + " | indice " + e.Indice + " | pagine " + Genere(e.Chiavi[9]) + " / " + Genere(e.Chiavi[10]));
            }
        }

        // Elenco completo della partita. Tipi: 0-1 gol, 2 autogol, 3 rigore, 5-14-15 espulsione, 38 ammonizione.
        bool DaFatti()
        {
            Partita p = Esito;
            Dictionary<string, int> lati = new Dictionary<string, int>();
            foreach (Evento e in eventi)
            {
                if (e.Lista != 2 || e.Indice.Length == 0) continue;
                int lato = Lato(p, e.Squadra);
                int gia;
                if (lato > 0) lati[e.Indice] = lati.TryGetValue(e.Indice, out gia) && gia != lato ? 3 : lato;
            }
            List<Rete> reti = new List<Rete>();
            int casa = 0;
            foreach (Evento e in eventi)
            {
                if (e.Lista != 2) continue;
                bool gol = e.Tipo >= 0 && e.Tipo <= 3, rosso = e.Tipo == 5 || e.Tipo == 14 || e.Tipo == 15;
                if (!gol && !rosso && e.Tipo != 38) continue;
                int lato = Lato(p, e.Squadra);
                if (lato == 0) lati.TryGetValue(e.Indice, out lato);
                if (e.Nome.Length == 0 || lato == 0 || lato == 3) { if (gol) reti.Add(null); continue; }
                foreach (string minuto in Minuti(e.Minuto))
                {
                    if (gol)
                    {
                        Rete r = Nuova(e.Nome, minuto, (lato == 1) != (e.Tipo == 2), e.Tipo == 2, e.Tipo == 3);
                        r.Chi = e.Chi;
                        if (e.Tipo != 2) { r.Assist = e.Assist; r.ChiAssist = e.ChiAssist; }
                        if (r.Casa) casa++;
                        reti.Add(r);
                    }
                    else p.Cartellini.Add(NuovoCartellino(e.Nome, minuto, lato == 1, rosso, e.Chi));
                }
            }
            if (reti.Contains(null) || casa != p.GolCasa || reti.Count - casa != p.GolOspiti) return false;
            p.Reti.AddRange(reti);
            p.MarcatoriSicuri = true;
            return true;
        }

        // Un elenco per squadra: 3 e 4 quelli lunghi, 0 e 1 quelli brevi. Tipi: 0 gol, 1 autogol, 2 rigore, 3 espulsione.
        bool DaInfo(int prima)
        {
            Partita p = Esito;
            // Non e' detto sotto quale squadra il gioco scriva gli autogol: decide il punteggio.
            for (int prova = 0; prova < 2; prova++)
            {
                List<Rete> reti = new List<Rete>();
                int casa = 0;
                foreach (Evento e in eventi)
                {
                    if ((e.Lista != prima && e.Lista != prima + 1) || e.Tipo < 0 || e.Tipo > 2 || e.Nome.Length == 0) continue;
                    List<string> minuti = Minuti(e.Minuto);
                    foreach (string minuto in minuti)
                    {
                        Rete r = Nuova(e.Nome, minuto, (e.Lista == prima) != (e.Tipo == 1 && prova == 1), e.Tipo == 1, e.Tipo == 2);
                        // Con piu' gol nella stessa voce non si sa a quale si riferisca l'assist.
                        r.Chi = e.Chi;
                        if (e.Tipo == 0 && minuti.Count == 1) { r.Assist = e.Assist; r.ChiAssist = e.ChiAssist; }
                        if (r.Casa) casa++;
                        reti.Add(r);
                    }
                }
                if (casa != p.GolCasa || reti.Count - casa != p.GolOspiti) continue;
                p.Reti.AddRange(reti);
                p.MarcatoriSicuri = true;
                break;
            }
            if (p.Cartellini.Count > 0) return p.MarcatoriSicuri;
            foreach (Evento e in eventi)
                if ((e.Lista == prima || e.Lista == prima + 1) && e.Tipo == 3 && e.Nome.Length > 0)
                    foreach (string minuto in Minuti(e.Minuto)) p.Cartellini.Add(NuovoCartellino(e.Nome, minuto, e.Lista == prima, true, e.Chi));
            return p.MarcatoriSicuri;
        }

        // "19', 61'" sono due gol dello stesso giocatore; il testo puo' avere una sigla davanti.
        static List<string> Minuti(string testo)
        {
            List<string> l = new List<string>();
            foreach (System.Text.RegularExpressions.Match m in Minuto.Matches(testo)) l.Add(m.Value.Replace(" ", ""));
            if (l.Count == 0) l.Add("");
            return l;
        }

        static Rete Nuova(string nome, string minuto, bool casa, bool autogol, bool rigore)
        {
            Rete r = new Rete();
            r.Nome = nome; r.Minuto = minuto; r.Casa = casa; r.Autogol = autogol; r.Rigore = rigore;
            return r;
        }

        static Cartellino NuovoCartellino(string nome, string minuto, bool casa, bool rosso, TypedValue chi)
        {
            Cartellino c = new Cartellino();
            c.Nome = nome; c.Minuto = minuto; c.Casa = casa; c.Rosso = rosso; c.Chi = chi;
            return c;
        }

        // Riserva: "J. Areso 39', L. Sonnenwald 55'". Vale solo se i gol contati tornano con il punteggio.
        void DaTesto()
        {
            List<Rete> casa = Scomponi(scrittiCasa, true), ospiti = Scomponi(scrittiOspiti, false);
            Esito.Diario.AppendLine("gol nel testo: " + casa.Count + "-" + ospiti.Count);
            if (casa.Count != Esito.GolCasa || ospiti.Count != Esito.GolOspiti) return;
            Esito.Reti.Clear();
            Esito.Reti.AddRange(casa);
            Esito.Reti.AddRange(ospiti);
            Esito.MarcatoriSicuri = true;
        }

        static List<Rete> Scomponi(string testo, bool casa)
        {
            List<Rete> reti = new List<Rete>();
            string ultimo = "";
            foreach (string pezzo in testo.Split(',', ';'))
            {
                System.Text.RegularExpressions.Match m = Gol.Match(pezzo.Trim());
                if (!m.Success) continue;
                string nome = m.Groups["nome"].Value, nota = (nome + m.Groups["nota"].Value).ToLowerInvariant();
                int parentesi = nome.IndexOf('(');
                if (parentesi >= 0) nome = nome.Substring(0, parentesi);
                nome = nome.Trim();
                if (nome.Length == 0) nome = ultimo;
                if (nome.Length == 0) continue;
                ultimo = nome;
                Rete r = new Rete();
                r.Nome = nome;
                r.Minuto = m.Groups["minuto"].Value.Replace(" ", "");
                r.Casa = casa;
                r.Autogol = nota.Contains("(aut") || nota.Contains("(ag");
                r.Rigore = nota.Contains("(rig") || nota.Contains("(pen");
                reti.Add(r);
            }
            return reti;
        }

        // "Lorenzo Sgarbi" diventa "L. Sgarbi"; i nomi d'arte restano interi.
        static string Breve(string nome, string cognome)
        {
            if (cognome.Length == 0 || nome.Length <= cognome.Length + 1 || !nome.EndsWith(" " + cognome)) return nome;
            return nome.Substring(0, 1) + ". " + cognome;
        }
    }

    // Bind e Set generati da Il2CppInterop passano l'involucro del testo invece del testo,
    // e il gioco riceve un percorso vuoto. Qui le stesse funzioni sono chiamate con il testo vero.
    internal static unsafe class Diretto
    {
        static IntPtr collega, scrivi;

        static IntPtr Funzione(string nome)
        {
            var campo = typeof(Bindings).GetField("NativeMethodInfoPtr_" + nome,
                System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
            if (campo == null) throw new Exception("funzione assente: " + nome);
            IntPtr f = (IntPtr)campo.GetValue(null);
            if (f == IntPtr.Zero) throw new Exception("funzione vuota: " + nome);
            return f;
        }

        internal static Bindings.Key Collega(BindingSubsystem dati, string percorso, Bindings.ValueChangedCallback richiamo)
        {
            if (collega == IntPtr.Zero) collega = Funzione("Bind_Public_Key_byref_ReadOnlySpan_1_Char_Object_ValueChangedCallback_0");
            fixed (char* testo = percorso)
            {
                long* tratto = stackalloc long[2];
                tratto[0] = (long)testo;
                tratto[1] = percorso.Length;
                void** p = stackalloc void*[3];
                p[0] = tratto;
                p[1] = (void*)dati.Pointer;
                p[2] = (void*)richiamo.Pointer;
                return Chiama(collega, dati, p);
            }
        }

        internal static Bindings.Key Scrivi(BindingSubsystem dati, string percorso, TypedValue valore)
        {
            if (scrivi == IntPtr.Zero) scrivi = Funzione("Set_Public_Key_byref_ReadOnlySpan_1_Char_TypedValue_NodeFlags_SetFlags_0");
            fixed (char* testo = percorso)
            {
                long* tratto = stackalloc long[2];
                tratto[0] = (long)testo;
                tratto[1] = percorso.Length;
                long nodo = (long)Bindings.NodeFlags.None, modo = (long)Bindings.SetFlags.UpdateHandler;
                void** p = stackalloc void*[4];
                p[0] = tratto;
                p[1] = (void*)valore.Pointer;
                p[2] = &nodo;
                p[3] = &modo;
                return Chiama(scrivi, dati, p);
            }
        }

        static Bindings.Key Chiama(IntPtr funzione, BindingSubsystem dati, void** p)
        {
            IntPtr errore = IntPtr.Zero;
            IntPtr esito = IL2CPP.il2cpp_runtime_invoke(funzione, dati.Pointer, p, ref errore);
            if (errore != IntPtr.Zero || esito == IntPtr.Zero) throw new Exception("il gioco ha rifiutato il percorso");
            return *(Bindings.Key*)IL2CPP.il2cpp_object_unbox(esito);
        }
    }

    // Trova i loghi nella cartella "graphics" dell'utente seguendo i config.xml dei pacchetti.
    // La ricerca legge solo file e gira a parte, cosi' il gioco non rallenta.
    // Il volto di un giocatore come lo mostra FM, compresi quelli che il gioco disegna per i suoi giocatori inventati.
    // Si chiede al gioco con gli stessi dati della sua interfaccia e si aspetta che sia pronto.
    internal static class Volti
    {
        const int Attesa = 60000, Pausa = 5000, Prove = 3;
        static long codice, generato;
        static string partita = "", indirizzo = "";
        // Tenuti vivi qui finche' il gioco non ha finito.
        static Il2CppSystem.Object ricetta;
        static ResourceHandle<UnityEngine.Texture2D> richiesta;
        static bool attiva;
        static int prove, scade, prossimo = Environment.TickCount;

        internal static string Chiedi(long id, string firma, TypedValue numero, TypedValue rigenerato, TypedValue donna, TypedValue aspetto, TypedValue giorno)
        {
            if (id == codice && firma == partita && (attiva || generato == id)) return indirizzo;
            Chiudi();
            // Lo stesso codice puo' indicare un'altra persona in un'altra carriera: il volto si richiede a ogni partita.
            if (generato != 0) Loghi.Scorda(Loghi.Volto(generato));
            generato = 0;
            codice = id;
            partita = firma;
            indirizzo = "";
            try { indirizzo = Indirizzo(numero, rigenerato, donna, aspetto, giorno); }
            catch (Exception e) { Regista.Errore("volto", e); }
            // "person_default" e' la risposta per chi non ha una foto.
            if (indirizzo.Length == 0 || indirizzo.StartsWith("person_default", StringComparison.Ordinal)) return indirizzo;
            attiva = true;
            prove = 0;
            prossimo = Environment.TickCount;
            scade = prossimo + Attesa;
            return indirizzo;
        }

        // I numeri sono i nomi che il gioco da' ai campi: codice, generato, donna, aspetto, giorno.
        static string Indirizzo(TypedValue numero, TypedValue rigenerato, TypedValue donna, TypedValue aspetto, TypedValue giorno)
        {
            if (numero == null) return "";
            DynamicReference r = new DynamicReference();
            r.Add(1970170212u, numero);
            if (rigenerato != null) r.Add(1349674343u, rigenerato);
            if (donna != null) r.Add(1316385136u, donna);
            if (aspetto != null) r.Add(1094857046u, aspetto);
            if (giorno != null) r.Add(1131498817u, giorno);
            Il2CppSystem.Object dati;
            string t = FM.UI.DatabaseObjectImageHelpers.ConvertDynamicReferenceToAddressableID(r, (FM.UI.DatabaseTableType)1, out dati, false);
            ricetta = dati;
            return t ?? "";
        }

        internal static void Battito(int ora)
        {
            if (!attiva || ora - prossimo < 0) return;
            prossimo = ora + 200;
            try { Passo(ora); }
            catch (Exception e) { Regista.Errore("volto", e); Chiudi(); }
        }

        static void Passo(int ora)
        {
            if (ora - scade >= 0) { Chiudi(); return; }
            // Prima si finisce di cercare tra le foto di chi gioca.
            long id = Loghi.Volto(codice);
            if (!Loghi.Cercato(id)) return;
            if (Loghi.Pronto(id)) { Chiudi(); return; }
            if (richiesta == null)
            {
                prove++;
                richiesta = ResourcesSubsystem.LoadAssetAsync<UnityEngine.Texture2D>(indirizzo, null, ricetta);
                return;
            }
            if (!richiesta.IsCompleted) return;
            UnityEngine.Texture2D t = richiesta.Result;
            byte[] b = t == null ? null : Loghi.Copia(t, 0);
            Lascia();
            if (b != null)
            {
                Loghi.Aggiungi(id, b);
                generato = codice;
                Chiudi();
            }
            else if (prove >= Prove) Chiudi();
            else prossimo = ora + Pausa;
        }

        static void Lascia()
        {
            ResourceHandle<UnityEngine.Texture2D> r = richiesta;
            richiesta = null;
            if (r == null) return;
            try { r.Release(); }
            catch (Exception e) { Regista.Errore("volto", e); }
        }

        static void Chiudi()
        {
            attiva = false;
            Lascia();
            ricetta = null;
        }
    }

    internal static class Loghi
    {
        static readonly object chiave = new object();
        static readonly Dictionary<long, byte[]> dati = new Dictionary<long, byte[]>();
        static readonly HashSet<long> chiesti = new HashSet<long>();
        static readonly Dictionary<long, UnityEngine.Texture2D> pronti = new Dictionary<long, UnityEngine.Texture2D>();
        static string guasto = "";

        const long Persone = 1000000000000;

        // Le persone hanno codici propri, che potrebbero coincidere con quelli dei club.
        internal static long Volto(long id) { return id > 0 ? Persone + id : 0; }

        static int ricerche;

        // Vero quando l'immagine e' gia' stata cercata nella cartella graphics.
        internal static bool Cercato(long id)
        {
            lock (chiave) return chiesti.Contains(id) && ricerche == 0;
        }

        // Un'immagine presa dal gioco: quelle della cartella graphics hanno la precedenza.
        internal static void Aggiungi(long id, byte[] b)
        {
            lock (chiave) if (!dati.ContainsKey(id)) dati[id] = b;
        }

        internal static void Scorda(long id)
        {
            lock (chiave) dati.Remove(id);
            pronti.Remove(id);
        }

        // I codici negativi indicano una competizione.
        internal static void Cerca(params long[] ids)
        {
            List<long> mancano = new List<long>();
            lock (chiave) foreach (long id in ids) if (id != 0 && chiesti.Add(id)) mancano.Add(id);
            if (mancano.Count == 0) return;
            Interlocked.Increment(ref ricerche);
            Thread t = new Thread(delegate() { try { Leggi(mancano); } finally { Interlocked.Decrement(ref ricerche); } });
            t.IsBackground = true;
            t.Start();
        }

        const long PesoMassimo = 8 * 1024 * 1024;
        const int LatoMassimo = 4096;
        static string radice = "";

        static void Leggi(List<long> ids)
        {
            try
            {
                radice = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                    "Sports Interactive\\Football Manager 27\\graphics");
                if (Directory.Exists(radice)) Scorri(radice, ids, 0);
                else guasto = "cartella graphics non trovata";
            }
            catch (Exception e) { guasto = e.Message; }
        }

        static void Scorri(string cartella, List<long> ids, int livello)
        {
            if (ids.Count == 0 || livello > 8) return;
            string config = Path.Combine(cartella, "config.xml");
            if (File.Exists(config)) Config(cartella, config, ids);
            foreach (string sotto in Directory.GetDirectories(cartella)) Scorri(sotto, ids, livello + 1);
        }

        static void Config(string cartella, string config, List<long> ids)
        {
            // Testo da cercare, preparato una volta sola: un pacchetto di volti ha oltre mezzo milione di righe.
            List<string> aghi = new List<string>();
            foreach (long id in ids)
                aghi.Add(id < 0 ? "pictures/comp/" + -id + "/logo\"" : id > Persone ? "pictures/person/" + (id - Persone) + "/portrait\"" : "/" + id + "/logo\"");
            foreach (string riga in File.ReadLines(config))
            {
                if (ids.Count == 0) return;
                for (int i = ids.Count - 1; i >= 0; i--)
                {
                    if (riga.IndexOf(aghi[i], StringComparison.Ordinal) < 0) continue;
                    if (ids[i] > 0 && ids[i] < Persone && riga.IndexOf("pictures/club/", StringComparison.Ordinal) < 0
                        && riga.IndexOf("pictures/team/", StringComparison.Ordinal) < 0) continue;
                    int da = riga.IndexOf("from=\"", StringComparison.Ordinal);
                    if (da < 0) continue;
                    da += 6;
                    int a = riga.IndexOf('"', da);
                    if (a < 0) continue;
                    byte[] b = Immagine(cartella, riga.Substring(da, a - da));
                    if (b == null) continue;
                    lock (chiave) dati[ids[i]] = b;
                    ids.RemoveAt(i);
                    aghi.RemoveAt(i);
                }
            }
        }

        // I percorsi vengono da pacchetti scaricati, quindi non ci si fida: niente dischi, computer di rete
        // o cartelle fuori da "graphics", controllati prima di toccare il file. E solo PNG di misura ragionevole.
        static byte[] Immagine(string cartella, string nome)
        {
            try
            {
                nome = nome.Replace('/', '\\');
                if (nome.Length == 0 || nome[0] == '\\' || nome.IndexOf(':') >= 0) return null;
                string file = Path.GetFullPath(Path.Combine(cartella, nome + ".png"));
                if (!file.StartsWith(Path.GetFullPath(radice) + "\\", StringComparison.OrdinalIgnoreCase)) return null;
                FileInfo f = new FileInfo(file);
                if (!f.Exists || f.Length < 24 || f.Length > PesoMassimo) return null;
                byte[] b = File.ReadAllBytes(file);
                byte[] firma = { 137, 80, 78, 71, 13, 10, 26, 10 };
                for (int i = 0; i < firma.Length; i++) if (b[i] != firma[i]) return null;
                return Lato(b, 16) && Lato(b, 20) ? b : null;
            }
            catch (Exception) { return null; }
        }

        static bool Lato(byte[] b, int da)
        {
            long n = ((long)b[da] << 24) | ((long)b[da + 1] << 16) | ((long)b[da + 2] << 8) | b[da + 3];
            return n > 0 && n <= LatoMassimo;
        }

        internal static string Stato(long id)
        {
            lock (chiave) return dati.ContainsKey(id) ? "trovato" : "manca " + guasto;
        }

        internal static bool Pronto(long id)
        {
            lock (chiave) return dati.ContainsKey(id);
        }

        internal static byte[] Dati(long id)
        {
            byte[] b;
            lock (chiave) return dati.TryGetValue(id, out b) ? b : null;
        }

        internal static UnityEngine.Texture2D Immagine(long id)
        {
            UnityEngine.Texture2D t;
            if (pronti.TryGetValue(id, out t) && t != null) return t;
            byte[] b;
            lock (chiave) if (!dati.TryGetValue(id, out b)) return null;
            t = DaByte(b);
            pronti[id] = t;
            return t;
        }

        // La sagoma che FM mostra a chi non ha una foto. Si prende dal gioco installato: non e' tra i file del plugin.
        const string PaccoSagome = "fm_Data\\StreamingAssets\\AddrData\\players-default_assets_all.bundle";
        const string NomePacco = "e6c274bd49f123161224b2a7d63183d9.bundle", NomeSagoma = "12baf6c97e47dbb43bdfbe4c18e924ca";
        const int LatoSagoma = 180;
        static byte[] sagoma;
        static UnityEngine.Texture2D sagomaPronta;
        static int prossimaSagoma = Environment.TickCount;

        internal static byte[] DatiSagoma()
        {
            int ora = Environment.TickCount;
            if (sagoma != null || ora - prossimaSagoma < 0) return sagoma;
            prossimaSagoma = ora + 5000;
            try { sagoma = CopiaSagoma(); }
            catch (Exception e) { Regista.Errore("sagoma", e); }
            return sagoma;
        }

        internal static UnityEngine.Texture2D Sagoma()
        {
            if (sagomaPronta != null) return sagomaPronta;
            byte[] b = DatiSagoma();
            if (b != null) sagomaPronta = DaByte(b);
            return sagomaPronta;
        }

        static byte[] CopiaSagoma()
        {
            // Se il gioco ha gia' aperto il pacchetto si usa il suo, senza chiuderlo; un pacchetto non si apre due volte.
            var aperti = UnityEngine.AssetBundle.GetAllLoadedAssetBundles_Native();
            for (int i = 0; aperti != null && i < aperti.Length; i++)
                if (aperti[i] != null && aperti[i].name == NomePacco) return Copia(aperti[i]);
            string file = Path.Combine(Paths.GameRootPath, PaccoSagome);
            if (!File.Exists(file)) return null;
            // Chiedere il risultato subito fa finire il caricamento sul posto: sono 160 KB.
            UnityEngine.AssetBundle pacco = UnityEngine.AssetBundle.LoadFromFileAsync(file).assetBundle;
            if (pacco == null) return null;
            try { return Copia(pacco); }
            finally { pacco.Unload(true); }
        }

        static byte[] Copia(UnityEngine.AssetBundle pacco)
        {
            UnityEngine.Object o = pacco.LoadAssetAsync(NomeSagoma, Regista.Tipo<UnityEngine.Texture2D>()).asset;
            UnityEngine.Texture2D t = o == null ? null : o.TryCast<UnityEngine.Texture2D>();
            if (t == null) return null;
            // La sagoma sta nell'angolo in basso a sinistra: il resto e' vuoto.
            return Copia(t, LatoSagoma);
        }

        // Le immagini del gioco stanno solo nella scheda video: si disegna su una superficie e si rilegge.
        // Con un lato si tiene solo il quadrato in basso a sinistra; con 0 tutta l'immagine.
        internal static byte[] Copia(UnityEngine.Texture2D t, int lato)
        {
            int larga = t.width, alta = t.height;
            while (larga > 512 || alta > 512) { larga /= 2; alta /= 2; }
            int tieni = lato > 0 ? lato : larga, righe = lato > 0 ? lato : alta;
            if (larga < 1 || alta < 1 || larga < tieni || alta < righe) return null;
            UnityEngine.RenderTexture prima = UnityEngine.RenderTexture.active;
            UnityEngine.RenderTexture tela = new UnityEngine.RenderTexture(larga, alta, 0);
            UnityEngine.Texture2D copia = new UnityEngine.Texture2D(larga, alta);
            try
            {
                UnityEngine.Graphics.Blit(t, tela);
                UnityEngine.RenderTexture.active = tela;
                copia.ReadPixels(new UnityEngine.Rect(0f, 0f, larga, alta), 0, 0);
                // Quattro byte per punto, dalla riga piu' bassa.
                var punti = copia.GetRawTextureData();
                if (punti == null || punti.Length < larga * alta * 4) return null;
                byte[] grezzo = new byte[(tieni * 4 + 1) * righe];
                for (int y = 0; y < righe; y++)
                    for (int x = 0; x < tieni * 4; x++)
                        grezzo[y * (tieni * 4 + 1) + 1 + x] = punti[(righe - 1 - y) * larga * 4 + x];
                return Qr.Png(grezzo, tieni, righe, 6);
            }
            finally
            {
                UnityEngine.RenderTexture.active = prima;
                tela.Release();
                UnityEngine.Object.Destroy(tela);
                UnityEngine.Object.Destroy(copia);
            }
        }

        internal static UnityEngine.Texture2D DaByte(byte[] b)
        {
            try
            {
                UnityEngine.Texture2D t = new UnityEngine.Texture2D(2, 2);
                t.hideFlags = UnityEngine.HideFlags.HideAndDontSave;
                return UnityEngine.ImageConversion.LoadImage(t, new Il2CppStructArray<byte>(b)) ? t : null;
            }
            catch (Exception e) { Regista.Errore("immagine", e); return null; }
        }
    }

    internal static class Icone
    {
        const string DatiChiudi = "iVBORw0KGgoAAAANSUhEUgAAAEAAAABACAYAAACqaXHeAAADUUlEQVR4Xu1aS44UMQx1zweuhTgBiM1IiD0SEkLMDdgP12DDBnEJdhxjxA2A+QS9ki1FprqT2E6VVJUntbq7KonzXpxP2XVIKdGecbZn8sAQYHjAzjE8YOcOMDxgeMCYAjvH7j3gwukA56r+g7O9WoTZ9QgA79GEce2xloURc3YPRGR6qrNOASH6nIi+EtF3InrF5PXoRAIDBoG1XZCHCO3A43Dj55zLP0v/4yPfu2hss6YPl9zm1Yzd13xP+lbT3lSmumBGSIx84478Tind8QfoIYIm/8D2/qQ0/f7J/TukNH2qeXnWgKeZy6MduOE9Ed2wH34mmq7jmgeXRHRHRFdE9IVtwt3RtqxBT8wGWtRSbvaSPQCj/8i/8Y3/UZ4wN/JiC/jLtt5bp55FANQ5Y4Nwd6CHCCXyIvQN90X61MSpqbDyFlkLeojQSh59aZr7wsUjAOrKah8pQit59MFE3roLaNEiRViUfJQAUZ6wOPlIAbwirEI+WgCrCKuR7yGARQTUkeMtTnX5Pq+3OteCN3fm8e4Cx+rXLoxvU0ov+CyxOPleHiCilETIRxpYdOSjzgElD9Ii3Cui+RFa0N3t86lQIhBxX4sA0nr0BZgGgBxvw+e8XgciCNa0ISJgzuMBRojmkDXgU/ZgYz7h1T7kWSNCrZBozW0WujoWwvrFjZvDXE2oVcpRTu/zx6YArotn9AiqLLoNirHSIQeE8+kAEbBQRsUTigNXLBA48nqf18R7BVVOcvAQPFW3NPKy1WHBe8cjnm+R0ZGlo33tIUAtednq0IfrjpGlRT2glTy2R6kTGVSpHtjqghVrgYW87POlY3NkoLXLSdBDvvbZoYsINSNbKhNBfjURSuRK9yPJryJCieCp+zJvewQzFlsTrAJIEqIHeasnLJYY0dnhnpGcWk9YNTssq7OkyKKf50+JIKfHVbPDeGEBWVp8I5OLrPB1lr01vbmRAdllZILRLoDsM67hcVneRlklOyzBzBw9IznaE3Kslh1+k1L6wS8ofMjS570iOSLCnF2TzamSEXMRmyWiOHMvYpntekJiUA4vREm4C7/NajYA8z7MrscDNgGPB2wCQ4BNDKMDQwCHeJvAEGATw+jAEMAh3iYwBNjEMDrwD+UF5D0pp4M/AAAAAElFTkSuQmCC";
        static UnityEngine.Texture2D chiudi;
        static readonly Dictionary<string, UnityEngine.Texture2D> file = new Dictionary<string, UnityEngine.Texture2D>();

        // Le immagini della card stanno nella cartella "img" del plugin.
        internal static UnityEngine.Texture2D Prendi(string nome)
        {
            UnityEngine.Texture2D t;
            if (file.TryGetValue(nome, out t) && t != null) return t;
            t = null;
            try { t = Loghi.DaByte(File.ReadAllBytes(Path.Combine(Plugin.Cartella, "img\\" + nome + (nome == "lamina" ? ".jpg" : ".png")))); }
            catch (Exception e) { Regista.Errore("immagine " + nome, e); }
            file[nome] = t;
            return t;
        }

        internal static UnityEngine.Texture2D Chiudi
        {
            get { if (chiudi == null) chiudi = Loghi.DaByte(Convert.FromBase64String(DatiChiudi)); return chiudi; }
        }
    }

    // Barlow, dalla cartella "fonts" del plugin. Se non si carica resta il carattere del gioco.
    internal static class Caratteri
    {
        internal const string Medio = "Barlow\\Barlow-Medium.ttf";
        internal const string Piccolo = "Barlow\\Barlow-SemiBold.ttf";
        internal const string Punteggio = "Barlow_Condensed\\BarlowCondensed-ExtraBold.ttf";
        static readonly Dictionary<string, FontAsset> pronti = new Dictionary<string, FontAsset>();
        static readonly HashSet<string> guasti = new HashSet<string>();

        internal static void Applica(VisualElement v, string nome)
        {
            if (guasti.Contains(nome)) return;
            try
            {
                FontAsset a;
                if (!pronti.TryGetValue(nome, out a) || a == null)
                {
                    string file = Path.Combine(Plugin.Cartella, "fonts\\" + nome);
                    if (!File.Exists(file)) throw new Exception("file assente");
                    UnityEngine.Font f = new UnityEngine.Font(file);
                    f.hideFlags = UnityEngine.HideFlags.HideAndDontSave;
                    a = FontAsset.CreateFontAsset(f);
                    if (a == null) throw new Exception("non leggibile");
                    a.hideFlags = UnityEngine.HideFlags.HideAndDontSave;
                    pronti[nome] = a;
                }
                v.style.unityFontDefinition = new StyleFontDefinition(FontDefinition.FromSDFFont(a));
            }
            catch (Exception e) { guasti.Add(nome); Regista.Errore("carattere " + nome, e); }
        }
    }

    internal class Testo
    {
        public float X, Y, L, A;
        public string Valore, Percorso;
    }

    internal static class Schermo
    {
        internal static readonly System.Text.RegularExpressions.Regex Stili = new System.Text.RegularExpressions.Regex("<[^<>]*>");
        const int MaxElementi = 40000;
        static int visitati;

        internal static UIDocument Principale()
        {
            UIDocument scelto = null;
            float ordine = float.MinValue;
            var oggetti = UnityEngine.Resources.FindObjectsOfTypeAll(Regista.Tipo<UIDocument>());
            if (oggetti == null) return null;
            for (int i = 0; i < oggetti.Length; i++)
            {
                if (oggetti[i] == null) continue;
                UIDocument d = oggetti[i].TryCast<UIDocument>();
                if (d == null) continue;
                VisualElement r = d.rootVisualElement;
                if (r == null || r.panel == null || !(r.worldBound.width > 600f)) continue;
                if (d.sortingOrder >= ordine) { ordine = d.sortingOrder; scelto = d; }
            }
            return scelto;
        }

        internal static List<Testo> Leggi()
        {
            List<Testo> lista = new List<Testo>();
            visitati = 0;
            var oggetti = UnityEngine.Resources.FindObjectsOfTypeAll(Regista.Tipo<UIDocument>());
            if (oggetti == null) return lista;
            for (int i = 0; i < oggetti.Length; i++)
            {
                if (oggetti[i] == null) continue;
                UIDocument d = oggetti[i].TryCast<UIDocument>();
                if (d == null) continue;
                VisualElement r = d.rootVisualElement;
                if (r == null || r.panel == null) continue;
                Visita(r, "", 0, lista);
            }
            return lista;
        }

        static void Visita(VisualElement e, string percorso, int livello, List<Testo> lista)
        {
            if (e == null || livello > 150 || visitati >= MaxElementi) return;
            visitati++;
            if (!e.visible) return;
            string nome = e.name;
            if (nome == Card.Nome) return;
            if (!string.IsNullOrEmpty(nome)) percorso = percorso.Length > 120 ? nome : percorso + "/" + nome;

            TextElement t = e.TryCast<TextElement>();
            if (t != null)
            {
                string v = t.text;
                if (!string.IsNullOrEmpty(v) && v.IndexOf('<') >= 0) v = Stili.Replace(v, "");
                if (!string.IsNullOrEmpty(v) && v.Trim().Length > 0)
                {
                    UnityEngine.Rect r = t.worldBound;
                    if (r.width > 0f && r.height > 0f)
                    {
                        Testo x = new Testo();
                        x.X = r.x; x.Y = r.y; x.L = r.width; x.A = r.height;
                        x.Valore = v; x.Percorso = percorso;
                        lista.Add(x);
                    }
                }
            }
            VisualElement.Hierarchy figli = e.hierarchy;
            int n = figli.childCount;
            for (int i = 0; i < n; i++) Visita(figli[i], percorso, livello + 1, lista);
        }

        // Il carattere si prende da un testo gia' visibile nel gioco.
        internal static FontDefinition Carattere(VisualElement e, int livello)
        {
            if (e == null || livello > 60) return null;
            TextElement t = e.TryCast<TextElement>();
            if (t != null && !string.IsNullOrEmpty(t.text)) return t.resolvedStyle.unityFontDefinition;
            VisualElement.Hierarchy figli = e.hierarchy;
            int n = figli.childCount;
            for (int i = 0; i < n; i++)
            {
                FontDefinition f = Carattere(figli[i], livello + 1);
                if (f != null) return f;
            }
            return null;
        }
    }

    // Pulsante con sola icona: fermandosi sopra compare cosa fa.
    internal class Tasto
    {
        const int Ritardo = 500;
        internal readonly VisualElement Corpo;
        readonly Button pulsante;
        readonly Label etichetta;
        // Tenuto vivo qui perche' il gioco non lo vede.
        readonly Action azione;
        bool sopra, mostrata;
        int daQuando;

        internal Tasto(UnityEngine.Texture2D icona, string testo, int lato, int misuraIcona, UnityEngine.Color fondo, Action azione, bool aDestra = false)
            : this(Pezzi.Figura(icona, misuraIcona), testo, lato, lato, fondo, azione, aDestra) { }

        internal Tasto(VisualElement figura, string testo, int largo, int alto, UnityEngine.Color fondo, Action azione, bool aDestra = false)
        {
            this.azione = azione;
            Corpo = Pezzi.Scatola();
            Corpo.style.width = Pezzi.Px(largo);
            Corpo.style.height = Pezzi.Px(alto);

            pulsante = new Button();
            IStyle s = pulsante.style;
            s.width = Pezzi.Px(largo); s.height = Pezzi.Px(alto); s.minWidth = Pezzi.Px(0);
            s.paddingLeft = Pezzi.Px(0); s.paddingRight = Pezzi.Px(0); s.paddingTop = Pezzi.Px(0); s.paddingBottom = Pezzi.Px(0);
            s.marginLeft = Pezzi.Px(0); s.marginRight = Pezzi.Px(0); s.marginTop = Pezzi.Px(0); s.marginBottom = Pezzi.Px(0);
            StyleFloat zero = new StyleFloat(0f);
            s.borderLeftWidth = zero; s.borderRightWidth = zero; s.borderTopWidth = zero; s.borderBottomWidth = zero;
            Pezzi.Raggio(s, alto / 2f);
            s.backgroundColor = new StyleColor(fondo);
            s.alignItems = new StyleEnum<Align>(Align.Center);
            s.justifyContent = new StyleEnum<Justify>(Justify.Center);
            pulsante.add_clicked(this.azione);
            pulsante.Add(figura);
            Corpo.Add(pulsante);

            etichetta = Pezzi.Etichetta(testo, 12, Pezzi.Chiaro, Caratteri.Piccolo);
            IStyle e = etichetta.style;
            e.position = new StyleEnum<Position>(Position.Absolute);
            // Compare dal lato dove c'e' posto.
            if (aDestra) e.left = Pezzi.Px(largo + 8); else e.right = Pezzi.Px(largo + 8);
            e.top = Pezzi.Px((alto - 24) / 2f);
            e.height = Pezzi.Px(24);
            e.paddingLeft = Pezzi.Px(10); e.paddingRight = Pezzi.Px(10); e.paddingTop = Pezzi.Px(4); e.paddingBottom = Pezzi.Px(4);
            e.backgroundColor = new StyleColor(Pezzi.FondoEtichetta);
            e.whiteSpace = new StyleEnum<WhiteSpace>(WhiteSpace.NoWrap);
            Pezzi.Raggio(e, 6);
            e.display = new StyleEnum<DisplayStyle>(DisplayStyle.None);
            Corpo.Add(etichetta);
        }

        internal void Battito(int ora)
        {
            bool adesso = pulsante.hasHoverPseudoState;
            if (adesso && !sopra) daQuando = ora;
            sopra = adesso;
            bool mostra = adesso && ora - daQuando >= Ritardo;
            if (mostra == mostrata) return;
            mostrata = mostra;
            etichetta.style.display = new StyleEnum<DisplayStyle>(mostra ? DisplayStyle.Flex : DisplayStyle.None);
        }
    }

    // Avviso di una versione nuova, solo nel menu principale. Il pulsante apre la pagina di GitHub nel browser.
    internal static class Avviso
    {
        const string Nome = "social90fm-update-notice";
        const string Domanda = "https://api.github.com/repos/superlongevity/social90fm/releases/latest";
        const string Pagina = "https://github.com/superlongevity/social90fm/releases/latest";
        const int RispostaMassima = 512 * 1024;
        static readonly System.Text.RegularExpressions.Regex Etichetta =
            new System.Text.RegularExpressions.Regex("\"tag_name\"\\s*:\\s*\"v?([0-9]{1,4}(?:\\.[0-9]{1,4}){1,2})\"");
        // Avvisi di altre mod nello stesso angolo: il nostro si mette sopra.
        static readonly string[] Altri = { "director-update-notice", "regeneratefm-update-notice" };

        static volatile string nuova;
        static bool chiesto, chiuso;
        static int prossimo = Environment.TickCount, visitati;
        static VisualElement menu, radice, avviso;
        // Tenuti vivi qui perche' il gioco non li vede.
        static Tasto scarica, chiudi;

        internal static void Battito(int ora)
        {
            if (chiuso || ora - prossimo < 0) return;
            prossimo = ora + (menu == null ? 2000 : 300);
            if (!chiesto) { chiesto = true; Chiedi(); return; }
            if (nuova == null) return;
            if (Carriera.Aperta) { Togli(); return; }
            if (menu == null) Cerca();
            if (menu == null) return;
            if (!Visibile(menu)) { Togli(); return; }
            if (avviso == null || avviso.panel == null) Mostra();
            avviso.style.bottom = Pezzi.Px(Altezza());
        }

        // Una sola domanda per avvio, in un filo a parte. Se non c'e' rete non succede nulla.
        static void Chiedi()
        {
            try
            {
                if (File.Exists(Path.Combine(Plugin.Cartella, "no-update-check.txt"))) { chiuso = true; return; }
                // Per vedere l'avviso senza una versione nuova: un file con dentro il numero da mostrare.
                string prova = Path.Combine(Plugin.Cartella, "test-update-notice.txt");
                if (File.Exists(prova)) { Valuta("\"tag_name\":\"" + File.ReadAllText(prova).Trim() + "\""); return; }
            }
            catch (Exception e) { Regista.Errore("avviso", e); return; }
            Thread t = new Thread(Scarica);
            t.IsBackground = true;
            t.Start();
        }

        static void Scarica()
        {
            try
            {
                HttpWebRequest r = (HttpWebRequest)WebRequest.Create(Domanda);
                r.UserAgent = "Social90FM/" + Plugin.Versione;
                r.Accept = "application/vnd.github+json";
                r.Timeout = 10000;
                r.ReadWriteTimeout = 10000;
                using (WebResponse w = r.GetResponse())
                using (Stream f = w.GetResponseStream())
                {
                    MemoryStream m = new MemoryStream();
                    byte[] b = new byte[8192];
                    int n;
                    while (m.Length < RispostaMassima && (n = f.Read(b, 0, b.Length)) > 0) m.Write(b, 0, n);
                    Valuta(Encoding.UTF8.GetString(m.ToArray()));
                }
            }
            catch (Exception e) { Plugin.Registro.LogInfo("Controllo aggiornamenti non riuscito: " + e.Message); }
        }

        // Dalla risposta si prende solo il numero di versione: niente altro testo o indirizzo arriva alla schermata.
        static void Valuta(string risposta)
        {
            var m = Etichetta.Match(risposta);
            if (!m.Success) return;
            string trovata = m.Groups[1].Value;
            if (Numero(trovata).CompareTo(Numero(Plugin.Versione)) <= 0) return;
            nuova = trovata;
            Plugin.Registro.LogInfo("Social90FM " + trovata + " disponibile: " + Pagina);
        }

        static Version Numero(string t)
        {
            string[] p = t.Split('.');
            return new Version(int.Parse(p[0]), int.Parse(p[1]), p.Length > 2 ? int.Parse(p[2]) : 0);
        }

        static bool Visibile(VisualElement e)
        {
            return e.panel != null && e.visible && e.resolvedStyle.display != DisplayStyle.None && e.worldBound.width > 0f;
        }

        // Il menu principale si riconosce dal suo pannello "intro-panel".
        static void Cerca()
        {
            var oggetti = UnityEngine.Resources.FindObjectsOfTypeAll(Regista.Tipo<UIDocument>());
            if (oggetti == null) return;
            visitati = 0;
            for (int i = 0; i < oggetti.Length; i++)
            {
                if (oggetti[i] == null) continue;
                UIDocument d = oggetti[i].TryCast<UIDocument>();
                if (d == null) continue;
                VisualElement r = d.rootVisualElement;
                if (r == null || r.panel == null) continue;
                VisualElement e = Trova(r, 0);
                if (e == null) continue;
                menu = e;
                radice = r;
                return;
            }
        }

        static VisualElement Trova(VisualElement e, int livello)
        {
            if (e == null || livello > 80 || visitati >= 15000) return null;
            visitati++;
            if (e.name == "intro-panel") return Visibile(e) ? e : null;
            VisualElement.Hierarchy figli = e.hierarchy;
            int n = figli.childCount;
            for (int i = 0; i < n; i++)
            {
                VisualElement t = Trova(figli[i], livello + 1);
                if (t != null) return t;
            }
            return null;
        }

        static float Altezza()
        {
            float basso = 24f;
            UnityEngine.Rect tutto = radice.worldBound;
            VisualElement.Hierarchy figli = radice.hierarchy;
            int n = figli.childCount;
            for (int i = 0; i < n; i++)
            {
                VisualElement e = figli[i];
                if (e == null || Array.IndexOf(Altri, e.name) < 0) continue;
                UnityEngine.Rect r = e.worldBound;
                if (r.height > 0f) basso = Math.Max(basso, tutto.y + tutto.height - r.y + 8f);
            }
            return basso;
        }

        static void Togli()
        {
            if (avviso != null) avviso.RemoveFromHierarchy();
            avviso = null; menu = null; radice = null; scarica = null; chiudi = null;
        }

        static void Mostra()
        {
            VisualElement v = Pezzi.Scatola();
            Pezzi.Riga(v);
            v.name = Nome;
            v.pickingMode = PickingMode.Position;
            v.style.position = new StyleEnum<Position>(Position.Absolute);
            v.style.right = Pezzi.Px(24);
            v.style.height = Pezzi.Px(48);
            v.style.paddingLeft = Pezzi.Px(16);
            v.style.paddingRight = Pezzi.Px(13);
            v.style.backgroundColor = new StyleColor(Pezzi.Fondo);
            Pezzi.Raggio(v.style, 24);
            FontDefinition carattere = Schermo.Carattere(radice, 0);
            if (carattere != null) v.style.unityFontDefinition = new StyleFontDefinition(carattere);

            v.Add(Pezzi.Figura(Icone.Prendi("capsule"), 53, 22));
            Label testo = Pezzi.Etichetta("Social90FM " + nuova + " is available", 14, Pezzi.Chiaro, Caratteri.Piccolo);
            testo.style.marginLeft = Pezzi.Px(12);
            testo.style.marginRight = Pezzi.Px(16);
            v.Add(testo);

            scarica = new Tasto(Pezzi.Etichetta("Download", 13, Pezzi.Fondo, Caratteri.Piccolo), "", 88, 28, Pezzi.OroPiatto, Apri);
            v.Add(scarica.Corpo);
            chiudi = new Tasto(Icone.Chiudi, "", 22, 10, Pezzi.VeloChiaro, Chiudi);
            chiudi.Corpo.style.marginLeft = Pezzi.Px(8);
            v.Add(chiudi.Corpo);

            radice.Add(v);
            v.BringToFront();
            avviso = v;
        }

        static void Apri()
        {
            try
            {
                System.Diagnostics.ProcessStartInfo p = new System.Diagnostics.ProcessStartInfo(Pagina);
                p.UseShellExecute = true;
                System.Diagnostics.Process.Start(p);
            }
            catch (Exception e) { Regista.Errore("apertura pagina", e); }
        }

        // Chiuso con la x, non torna fino al prossimo avvio.
        static void Chiudi()
        {
            chiuso = true;
            Togli();
        }
    }

    // Apre la pagina di un giocatore o di una squadra come fa il gioco quando si clicca un nome:
    // stesso evento, quindi stessa pagina e stesso "indietro".
    internal static class Pagine
    {
        internal static bool Apri(TypedValue chi)
        {
            try { return Manda(chi); }
            catch (Exception e) { Regista.Errore("pagina", e); return false; }
        }

        static bool Manda(TypedValue chi)
        {
            var elenco = GameSubsystems.s_subsystems;
            if (chi == null || chi.IsNull || elenco == null) return false;
            for (int i = 0; i < elenco.Count; i++)
            {
                ISubsystem s = elenco[i];
                EventSubsystem eventi = s == null ? null : s.TryCast<EventSubsystem>();
                if (eventi == null) continue;
                EmbeddedDataClickedEvent clic = new EmbeddedDataClickedEvent();
                clic.Record = EmbeddedDataClickedEvent.PackValueInRecordForEvent(chi);
                eventi.SendEvent(clic);
                return true;
            }
            return false;
        }
    }

    // Un nome da cliccare: si sottolinea al passaggio del mouse. Prende la misura del testo che contiene.
    internal class Collegamento
    {
        internal readonly VisualElement Corpo;
        // Tenuto vivo qui perche' il gioco non lo vede.
        readonly Action azione;
        // Mette e toglie la sottolineatura, senza spostare niente.
        internal Action<bool> Sottolinea;
        bool sopra;

        internal void Battito()
        {
            bool adesso = Corpo.hasHoverPseudoState;
            if (adesso == sopra) return;
            sopra = adesso;
            if (Sottolinea != null) Sottolinea(adesso);
        }

        internal Collegamento(Action azione)
        {
            this.azione = azione;
            Button b = new Button();
            IStyle s = b.style;
            s.width = new StyleLength(StyleKeyword.Auto); s.height = new StyleLength(StyleKeyword.Auto);
            s.minWidth = Pezzi.Px(0); s.minHeight = Pezzi.Px(0);
            s.paddingLeft = Pezzi.Px(0); s.paddingRight = Pezzi.Px(0); s.paddingTop = Pezzi.Px(0); s.paddingBottom = Pezzi.Px(0);
            s.marginLeft = Pezzi.Px(0); s.marginRight = Pezzi.Px(0); s.marginTop = Pezzi.Px(0); s.marginBottom = Pezzi.Px(0);
            StyleFloat zero = new StyleFloat(0f);
            s.borderLeftWidth = zero; s.borderRightWidth = zero; s.borderTopWidth = zero; s.borderBottomWidth = zero;
            s.backgroundColor = new StyleColor(new UnityEngine.Color(0f, 0f, 0f, 0f));
            Pezzi.Raggio(s, 0);
            b.add_clicked(this.azione);
            Corpo = b;
        }
    }

    internal static class Pezzi
    {
        internal static readonly UnityEngine.Color Fondo = new UnityEngine.Color(0.055f, 0.055f, 0.063f, 1f);
        internal static readonly UnityEngine.Color FondoTasto = new UnityEngine.Color(0.18f, 0.18f, 0.20f, 1f);
        // Sul colore i pulsanti sono un velo scuro, sull'incisione gia' scura uno chiaro.
        internal static readonly UnityEngine.Color Velo = new UnityEngine.Color(0f, 0f, 0f, 0.42f);
        internal static readonly UnityEngine.Color VeloChiaro = new UnityEngine.Color(1f, 1f, 1f, 0.16f);
        internal static readonly UnityEngine.Color OroPiatto = new UnityEngine.Color(0.851f, 0.722f, 0.471f, 1f);
        internal static readonly UnityEngine.Color Avorio = new UnityEngine.Color(0.953f, 0.925f, 0.878f, 1f);
        internal static readonly UnityEngine.Color FondoEtichetta = new UnityEngine.Color(0.26f, 0.26f, 0.29f, 1f);
        internal static readonly UnityEngine.Color Chiaro = new UnityEngine.Color(1f, 1f, 1f, 1f);
        internal static readonly UnityEngine.Color Grigio = new UnityEngine.Color(0.65f, 0.65f, 0.68f, 1f);

        internal static readonly UnityEngine.Color Tenue = new UnityEngine.Color(0.83f, 0.83f, 0.855f, 1f);
        // Lo stesso grigio del logo.
        internal static readonly UnityEngine.Color FirmaChiara = new UnityEngine.Color(1f, 1f, 1f, 0.6f);

        internal static StyleLength Px(float n) { return new StyleLength(n); }

        internal static VisualElement Scatola()
        {
            VisualElement v = new VisualElement();
            v.pickingMode = PickingMode.Ignore;
            return v;
        }

        internal static Label Etichetta(string testo, int corpo, UnityEngine.Color colore, string carattere)
        {
            Label l = new Label(testo);
            l.pickingMode = PickingMode.Ignore;
            l.style.fontSize = Px(corpo);
            l.style.color = new StyleColor(colore);
            l.style.whiteSpace = new StyleEnum<WhiteSpace>(WhiteSpace.NoWrap);
            l.style.marginLeft = Px(0); l.style.marginRight = Px(0); l.style.marginTop = Px(0); l.style.marginBottom = Px(0);
            l.style.paddingLeft = Px(0); l.style.paddingRight = Px(0); l.style.paddingTop = Px(0); l.style.paddingBottom = Px(0);
            Caratteri.Applica(l, carattere);
            return l;
        }

        internal static Image Figura(UnityEngine.Texture2D t, int lato) { return Figura(t, lato, lato); }

        internal static Image Figura(UnityEngine.Texture2D t, int larga, int alta)
        {
            Image i = new Image();
            i.pickingMode = PickingMode.Ignore;
            i.style.width = Px(larga);
            i.style.height = Px(alta);
            i.style.flexShrink = new StyleFloat(0f);
            if (t != null) i.image = t;
            return i;
        }

        internal static void Raggio(IStyle s, float r)
        {
            StyleLength v = Px(r);
            s.borderTopLeftRadius = v; s.borderTopRightRadius = v;
            s.borderBottomLeftRadius = v; s.borderBottomRightRadius = v;
        }

        internal static void Riga(VisualElement v)
        {
            v.style.flexDirection = new StyleEnum<FlexDirection>(FlexDirection.Row);
            v.style.alignItems = new StyleEnum<Align>(Align.Center);
        }
    }

    // Il tasto sinistro si legge da Windows: cosi' il clic arriva comunque anche al gioco.
    internal static class Mouse
    {
        [DllImport("user32.dll")]
        static extern short GetAsyncKeyState(int tasto);

        internal static bool Giu { get { return (GetAsyncKeyState(1) & 0x8000) != 0; } }
    }

    // Il colore della competizione, scurito quanto basta perche' il bianco si legga.
    internal static class Tinta
    {
        static readonly System.Text.RegularExpressions.Regex Numeri = new System.Text.RegularExpressions.Regex("[0-9]*\\.?[0-9]+");

        // Tre componenti da 0 a 1, o null se il testo non e' un colore.
        static float[] Leggi(string testo)
        {
            var m = Numeri.Matches(testo);
            if (!testo.StartsWith("RGBA(") || m.Count < 3) return null;
            float[] n = new float[m.Count];
            float massimo = 0f;
            for (int i = 0; i < n.Length; i++)
            {
                n[i] = float.Parse(m[i].Value, System.Globalization.CultureInfo.InvariantCulture);
                massimo = Math.Max(massimo, n[i]);
            }
            float scala = massimo > 1f ? 255f : 1f;
            return new float[] { n[0] / scala, n[1] / scala, n[2] / scala };
        }

        // Il primo colore vero: bianchi, grigi e neri non distinguono una competizione.
        internal static string Scegli(params string[] colori)
        {
            foreach (string testo in colori)
            {
                float[] c = Leggi(testo);
                if (c == null) continue;
                float alto = Math.Max(c[0], Math.Max(c[1], c[2])), basso = Math.Min(c[0], Math.Min(c[1], c[2]));
                if (alto > 0.15f && (alto - basso) / alto > 0.25f) return testo;
            }
            return "";
        }

        internal static UnityEngine.Color Fascia(string testo)
        {
            float[] c = Leggi(testo);
            if (c == null) c = new float[] { 0.07f, 0.125f, 0.26f };
            float luce = 0.2126f * c[0] + 0.7152f * c[1] + 0.0722f * c[2];
            if (luce > 0.3f) for (int i = 0; i < 3; i++) c[i] *= 0.3f / luce;
            return new UnityEngine.Color(c[0], c[1], c[2], 1f);
        }

        internal static string Web(UnityEngine.Color c)
        {
            return "#" + ((int)(c.r * 255f)).ToString("x2") + ((int)(c.g * 255f)).ToString("x2") + ((int)(c.b * 255f)).ToString("x2");
        }
    }

    internal class Voce
    {
        public int Ordine;
        public string Icona, Nome, Minuto, Assist;
        public bool Casa;
        public TypedValue Chi, ChiAssist;
    }

    // Passa la card al telefono: una pagina visibile solo nella rete locale, a un indirizzo casuale,
    // che si spegne da sola. Risponde soltanto con i file elencati qui.
    internal static class Condivisione
    {
        const int Durata = 180000, Massime = 16, TempoRichiesta = 8000;
        static TcpListener ascolto;
        static int attive;
        static int fine;

        // Restituisce l'immagine del codice da inquadrare, o null se non c'e' una rete.
        internal static byte[] Apri(Partita p, List<Voce> voci, bool giocatore)
        {
            try
            {
                Spegni();
                IPAddress casa = Indirizzo();
                if (casa == null) return null;
                byte[] caso = new byte[9];
                using (System.Security.Cryptography.RandomNumberGenerator g = System.Security.Cryptography.RandomNumberGenerator.Create()) g.GetBytes(caso);
                string segreto = Convert.ToBase64String(caso).Replace('+', '-').Replace('/', '_');
                Dictionary<string, byte[]> file = Prepara(p, voci, giocatore);
                TcpListener nuovo = new TcpListener(casa, 0);
                nuovo.Start();
                ascolto = nuovo;
                fine = Environment.TickCount + Durata;
                string host = nuovo.LocalEndpoint.ToString();
                Thread t = new Thread(delegate() { Ascolta(nuovo, host, "/" + segreto + "/", file); });
                t.IsBackground = true;
                t.Start();
                return Qr.Immagine("http://" + host + "/" + segreto + "/");
            }
            catch (Exception e)
            {
                Regista.Errore("condivisione", e);
                Spegni();
                return null;
            }
        }

        internal static void Battito(int ora)
        {
            if (ascolto != null && ora - fine >= 0) Spegni();
        }

        internal static bool Attiva { get { return ascolto != null; } }

        internal static void Spegni()
        {
            TcpListener vecchio = ascolto;
            ascolto = null;
            if (vecchio != null) vecchio.Stop();
        }

        // La scheda di rete che porta al router: esclude quelle virtuali.
        static IPAddress Indirizzo()
        {
            foreach (NetworkInterface n in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (n.OperationalStatus != OperationalStatus.Up || n.NetworkInterfaceType == NetworkInterfaceType.Loopback
                    || n.NetworkInterfaceType == NetworkInterfaceType.Tunnel || n.NetworkInterfaceType == NetworkInterfaceType.Ppp) continue;
                IPInterfaceProperties x = n.GetIPProperties();
                bool router = false;
                foreach (GatewayIPAddressInformation g in x.GatewayAddresses)
                    if (g.Address.AddressFamily == AddressFamily.InterNetwork && !g.Address.Equals(IPAddress.Any)) router = true;
                if (!router) continue;
                foreach (UnicastIPAddressInformation u in x.UnicastAddresses)
                    if (u.Address.AddressFamily == AddressFamily.InterNetwork && Privato(u.Address.GetAddressBytes())) return u.Address;
            }
            return null;
        }

        static bool Privato(byte[] b)
        {
            return b[0] == 10 || (b[0] == 192 && b[1] == 168) || (b[0] == 172 && b[1] >= 16 && b[1] < 32);
        }

        static Dictionary<string, byte[]> Prepara(Partita p, List<Voce> voci, bool giocatore)
        {
            Dictionary<string, byte[]> f = new Dictionary<string, byte[]>();
            foreach (string n in new string[] { "band", "incisione", "capsule", "logo", "goal", "owngoal", "yellow", "red", "assist",
                "voto0", "voto1", "voto2", "voto3", "voto4", "voto5", "voto6", "voto7", "voto8", "voto9", "votop" })
                f[n + ".png"] = Leggi("img\\" + n + ".png");
            f["lamina.jpg"] = Leggi("img\\lamina.jpg");
            f["medio.ttf"] = Leggi("fonts\\" + Caratteri.Medio);
            f["piccolo.ttf"] = Leggi("fonts\\" + Caratteri.Piccolo);
            f["punteggio.ttf"] = Leggi("fonts\\" + Caratteri.Punteggio);

            StringBuilder t = new StringBuilder("{");
            Campo(t, "vista", giocatore ? "giocatore" : "risultato");
            Campo(t, "colore", Tinta.Web(Tinta.Fascia(p.Colore)));
            Campo(t, "note", string.Join("\n", p.Note().ToArray()));
            Campo(t, "migliore", p.Migliore);
            Campo(t, "ruolo", p.Ruolo);
            Campo(t, "voto", p.Voto);
            string volto = Logo(f, "face.png", Loghi.Volto(p.IdMigliore));
            byte[] sagoma = volto.Length > 0 || p.Migliore.Length == 0 ? null : Loghi.DatiSagoma();
            if (sagoma != null) { volto = "sagoma.png"; f[volto] = sagoma; }
            Campo(t, "volto", volto);
            Campo(t, "logoMigliore", Logo(f, "club.png", p.ClubMigliore));
            Campo(t, "casa", p.NomeCasa);
            Campo(t, "ospiti", p.NomeOspiti);
            Campo(t, "punteggio", p.GolCasa + " - " + p.GolOspiti);
            Campo(t, "competizione", p.Competizione);
            Campo(t, "logoCasa", Logo(f, "home.png", p.IdCasa));
            Campo(t, "logoOspiti", Logo(f, "away.png", p.IdOspiti));
            Campo(t, "logoComp", Logo(f, "comp.png", -p.IdComp));
            t.Append("\"eventi\":[");
            for (int i = 0; i < voci.Count; i++)
            {
                Voce v = voci[i];
                t.Append(i > 0 ? ",{" : "{");
                Campo(t, "icona", v.Icona);
                Campo(t, "nome", v.Nome);
                Campo(t, "minuto", v.Minuto);
                Campo(t, "assist", v.Assist);
                t.Append("\"casa\":" + (v.Casa ? "true" : "false") + "}");
            }
            t.Append("]}");
            string pagina = File.ReadAllText(Path.Combine(Plugin.Cartella, "web\\card.html"), Encoding.UTF8);
            f[""] = new UTF8Encoding(false).GetBytes(pagina.Replace("/*DATI*/null", t.ToString()));
            return f;
        }

        static byte[] Leggi(string nome) { return File.ReadAllBytes(Path.Combine(Plugin.Cartella, nome)); }

        static string Logo(Dictionary<string, byte[]> f, string nome, long id)
        {
            byte[] b = Loghi.Dati(id);
            if (b == null) return "";
            f[nome] = b;
            return nome;
        }

        static void Campo(StringBuilder t, string nome, string valore)
        {
            t.Append("\"" + nome + "\":\"");
            foreach (char c in valore)
            {
                // Tutto cio' che potrebbe chiudere il testo o la pagina va scritto in codice.
                if (c < ' ' || c == '"' || c == '\\' || c == '<' || c == '>' || c == '&' || c > 126) t.Append("\\u" + ((int)c).ToString("x4"));
                else t.Append(c);
            }
            t.Append("\",");
        }

        static void Ascolta(TcpListener l, string host, string base1, Dictionary<string, byte[]> file)
        {
            try
            {
                while (true)
                {
                    TcpClient c = l.AcceptTcpClient();
                    // Oltre il limite si chiude subito: nessuno sulla rete deve poter rallentare il gioco.
                    if (Interlocked.Increment(ref attive) > Massime)
                    {
                        Interlocked.Decrement(ref attive);
                        c.Close();
                        continue;
                    }
                    Thread t = new Thread(delegate() { Rispondi(c, host, base1, file); });
                    t.IsBackground = true;
                    t.Start();
                }
            }
            catch (Exception) { }
        }

        static void Rispondi(TcpClient c, string host, string base1, Dictionary<string, byte[]> file)
        {
            try
            {
                int inizio = Environment.TickCount;
                c.ReceiveTimeout = 3000;
                c.SendTimeout = 10000;
                NetworkStream s = c.GetStream();
                byte[] b = new byte[4096];
                int n = 0;
                string testo = "";
                while (n < b.Length && testo.IndexOf("\r\n\r\n", StringComparison.Ordinal) < 0)
                {
                    int k = s.Read(b, n, b.Length - n);
                    // Il limite vale per tutta la richiesta, non solo per ogni pezzo.
                    if (k <= 0 || Environment.TickCount - inizio > TempoRichiesta) return;
                    n += k;
                    testo = Encoding.ASCII.GetString(b, 0, n);
                }
                string[] riga = testo.Split(' ');
                byte[] corpo = null;
                string nome = "";
                if (riga.Length > 2 && riga[0] == "GET" && riga[1].StartsWith(base1, StringComparison.Ordinal)
                    && testo.IndexOf("\r\nHost: " + host + "\r\n", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    nome = riga[1].Substring(base1.Length);
                    file.TryGetValue(nome, out corpo);
                }
                string tipo = nome.EndsWith(".png") ? "image/png" : nome.EndsWith(".jpg") ? "image/jpeg" : nome.EndsWith(".ttf") ? "font/ttf" : "text/html; charset=utf-8";
                byte[] testa = Encoding.ASCII.GetBytes("HTTP/1.1 " + (corpo != null ? "200 OK" : "404 Not Found") + "\r\nContent-Type: " + tipo
                    + "\r\nContent-Length: " + (corpo != null ? corpo.Length : 0) + "\r\nCache-Control: no-store\r\nX-Content-Type-Options: nosniff\r\nReferrer-Policy: no-referrer"
                    + "\r\nContent-Security-Policy: default-src 'none'; img-src 'self' data:; font-src 'self'; style-src 'unsafe-inline'; script-src 'unsafe-inline'; base-uri 'none'; form-action 'none'; frame-ancestors 'none'\r\nConnection: close\r\n\r\n");
                s.Write(testa, 0, testa.Length);
                if (corpo != null) s.Write(corpo, 0, corpo.Length);
                s.Flush();
            }
            catch (Exception) { }
            finally
            {
                c.Close();
                Interlocked.Decrement(ref attive);
            }
        }
    }

    // Codice QR versione 3, correzione M: 29 moduli per lato, fino a 42 caratteri.
    internal static class Qr
    {
        const int Lato = 29, Dati = 44, Correzione = 26, Modulo = 10, Bordo = 3;

        internal static byte[] Immagine(string testo)
        {
            bool[,] q = Crea(Encoding.ASCII.GetBytes(testo));
            int lato = (Lato + 2 * Bordo) * Modulo;
            // Ogni riga del PNG comincia con un byte che dice "nessun filtro".
            byte[] grezzo = new byte[(lato + 1) * lato];
            for (int y = 0; y < lato; y++)
                for (int x = 0; x < lato; x++)
                {
                    int a = y / Modulo - Bordo, b = x / Modulo - Bordo;
                    bool nero = a >= 0 && b >= 0 && a < Lato && b < Lato && q[a, b];
                    grezzo[y * (lato + 1) + 1 + x] = (byte)(nero ? 0 : 255);
                }
            return Png(grezzo, lato, lato, 0);
        }

        static bool[,] Crea(byte[] testo)
        {
            if (testo.Length > 42) throw new Exception("indirizzo troppo lungo per il codice");
            byte[] tutto = new byte[Dati + Correzione];
            int pos = 0;
            Metti(tutto, ref pos, 4, 4);
            Metti(tutto, ref pos, testo.Length, 8);
            foreach (byte b in testo) Metti(tutto, ref pos, b, 8);
            // Quattro zeri chiudono il testo e lo portano a un numero intero di byte.
            pos += 4;
            for (int i = pos / 8, k = 0; i < Dati; i++, k++) tutto[i] = (byte)(k % 2 == 0 ? 0xEC : 0x11);
            Array.Copy(Resto(tutto), 0, tutto, Dati, Correzione);

            bool[,] q = new bool[Lato, Lato], fisso = new bool[Lato, Lato];
            for (int i = 0; i < Lato; i++) { Segna(q, fisso, 6, i, i % 2 == 0); Segna(q, fisso, i, 6, i % 2 == 0); }
            Angolo(q, fisso, 3, 3);
            Angolo(q, fisso, 3, Lato - 4);
            Angolo(q, fisso, Lato - 4, 3);
            for (int y = -2; y <= 2; y++)
                for (int x = -2; x <= 2; x++) Segna(q, fisso, 22 + y, 22 + x, Math.Max(Math.Abs(x), Math.Abs(y)) != 1);
            Formato(q, fisso);

            int bit = 0;
            for (int destra = Lato - 1; destra >= 1; destra -= 2)
            {
                if (destra == 6) destra = 5;
                for (int v = 0; v < Lato; v++)
                    for (int j = 0; j < 2; j++)
                    {
                        int x = destra - j;
                        int y = ((destra + 1) & 2) == 0 ? Lato - 1 - v : v;
                        if (fisso[y, x]) continue;
                        bool nero = bit < tutto.Length * 8 && ((tutto[bit / 8] >> (7 - bit % 8)) & 1) == 1;
                        bit++;
                        q[y, x] = nero != ((x + y) % 2 == 0);
                    }
            }
            return q;
        }

        static void Metti(byte[] b, ref int pos, int valore, int quanti)
        {
            for (int i = quanti - 1; i >= 0; i--, pos++)
                if (((valore >> i) & 1) == 1) b[pos / 8] |= (byte)(128 >> (pos % 8));
        }

        static void Segna(bool[,] q, bool[,] fisso, int y, int x, bool nero)
        {
            if (y < 0 || x < 0 || y >= Lato || x >= Lato) return;
            q[y, x] = nero;
            fisso[y, x] = true;
        }

        static void Angolo(bool[,] q, bool[,] fisso, int cy, int cx)
        {
            for (int y = -4; y <= 4; y++)
                for (int x = -4; x <= 4; x++)
                {
                    int d = Math.Max(Math.Abs(x), Math.Abs(y));
                    Segna(q, fisso, cy + y, cx + x, d != 2 && d != 4);
                }
        }

        // Correzione M e maschera 0.
        static void Formato(bool[,] q, bool[,] fisso)
        {
            const int Bit = 0x5412;
            for (int i = 0; i < 15; i++)
            {
                bool nero = ((Bit >> i) & 1) == 1;
                if (i < 6) Segna(q, fisso, i, 8, nero);
                else if (i < 8) Segna(q, fisso, i + 1, 8, nero);
                else if (i == 8) Segna(q, fisso, 8, 7, nero);
                else Segna(q, fisso, 8, 14 - i, nero);
                if (i < 8) Segna(q, fisso, 8, Lato - 1 - i, nero);
                else Segna(q, fisso, Lato - 15 + i, 8, nero);
            }
            Segna(q, fisso, Lato - 8, 8, true);
        }

        static byte[] Resto(byte[] dati)
        {
            byte[] divisore = new byte[Correzione];
            divisore[Correzione - 1] = 1;
            int radice = 1;
            for (int i = 0; i < Correzione; i++)
            {
                for (int j = 0; j < Correzione; j++)
                {
                    divisore[j] = (byte)Per(divisore[j], radice);
                    if (j + 1 < Correzione) divisore[j] ^= divisore[j + 1];
                }
                radice = Per(radice, 2);
            }
            byte[] resto = new byte[Correzione];
            for (int i = 0; i < Dati; i++)
            {
                int f = dati[i] ^ resto[0];
                Array.Copy(resto, 1, resto, 0, Correzione - 1);
                resto[Correzione - 1] = 0;
                for (int j = 0; j < Correzione; j++) resto[j] ^= (byte)Per(divisore[j], f);
            }
            return resto;
        }

        static int Per(int a, int b)
        {
            int z = 0;
            for (int i = 7; i >= 0; i--) z = (z << 1) ^ ((z >> 7) * 0x11D) ^ (((b >> i) & 1) * a);
            return z;
        }

        // PNG in grigio, senza compressione.
        // Tipo 0: grigi. Tipo 6: colori con trasparenza.
        internal static byte[] Png(byte[] grezzo, int larga, int alta, byte tipo)
        {
            MemoryStream f = new MemoryStream();
            f.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }, 0, 8);
            MemoryStream t = new MemoryStream();
            Intero(t, (uint)larga);
            Intero(t, (uint)alta);
            t.Write(new byte[] { 8, tipo, 0, 0, 0 }, 0, 5);
            Blocco(f, "IHDR", t.ToArray());

            t = new MemoryStream();
            t.WriteByte(0x78); t.WriteByte(0x01);
            for (int da = 0; da < grezzo.Length; da += 65535)
            {
                int n = Math.Min(65535, grezzo.Length - da);
                t.WriteByte((byte)(da + n == grezzo.Length ? 1 : 0));
                t.WriteByte((byte)(n & 255)); t.WriteByte((byte)(n >> 8));
                t.WriteByte((byte)(~n & 255)); t.WriteByte((byte)((~n >> 8) & 255));
                t.Write(grezzo, da, n);
            }
            uint a = 1, b = 0;
            foreach (byte x in grezzo) { a = (a + x) % 65521; b = (b + a) % 65521; }
            Intero(t, (b << 16) | a);
            Blocco(f, "IDAT", t.ToArray());
            Blocco(f, "IEND", new byte[0]);
            return f.ToArray();
        }

        static void Blocco(MemoryStream f, string nome, byte[] dati)
        {
            byte[] tutto = new byte[dati.Length + 4];
            Encoding.ASCII.GetBytes(nome).CopyTo(tutto, 0);
            dati.CopyTo(tutto, 4);
            uint c = 0xFFFFFFFF;
            foreach (byte x in tutto)
            {
                c ^= x;
                for (int k = 0; k < 8; k++) c = (c & 1) == 1 ? (c >> 1) ^ 0xEDB88320 : c >> 1;
            }
            Intero(f, (uint)dati.Length);
            f.Write(tutto, 0, tutto.Length);
            Intero(f, ~c);
        }

        static void Intero(MemoryStream f, uint v)
        {
            f.WriteByte((byte)(v >> 24)); f.WriteByte((byte)(v >> 16)); f.WriteByte((byte)(v >> 8)); f.WriteByte((byte)v);
        }
    }

    // La card aperta, il codice da inquadrare oppure la capsula che la riapre: sempre nello stesso angolo.
    internal class Card
    {
        internal const string Nome = "social90fm-card";
        const int Durata = 8000;
        const int DopoIlMouse = 2000;

        readonly Partita p;
        VisualElement corpo;
        readonly List<Tasto> tasti = new List<Tasto>();
        readonly List<Collegamento> collegamenti = new List<Collegamento>();
        UnityEngine.Texture2D codice;
        bool aperta, premuto;
        const int Risultato = 0, Giocatore = 1, Codice = 2;
        int vista, precedente;
        int loghiMessi;
        int scadenza, prossimoControllo = Environment.TickCount;

        internal Card(Partita p) { this.p = p; }

        internal void Apri()
        {
            aperta = true;
            premuto = true;
            vista = Risultato;
            scadenza = Environment.TickCount + Durata;
            Aggiorna();
        }

        void Riduci()
        {
            aperta = false;
            Aggiorna();
        }

        void Vai(int nuova)
        {
            vista = nuova;
            scadenza = Environment.TickCount + Durata;
            Aggiorna();
        }

        void ApriGiocatore() { Vai(Giocatore); }

        void Indietro() { Vai(vista == Codice ? precedente : Risultato); }

        // Il codice passa al telefono la schermata da cui e' stato aperto.
        void ApriCodice()
        {
            byte[] immagine = Condivisione.Apri(p, Voci(), vista == Giocatore);
            codice = immagine == null ? null : Loghi.DaByte(immagine);
            precedente = vista;
            Vai(Codice);
        }

        internal void Aggiorna()
        {
            Elimina();
            Aggancia();
        }

        // Aperta la pagina la card si toglie di mezzo; la capsula la riapre.
        VisualElement Cliccabile(TypedValue chi, Action<bool> sottolinea)
        {
            Collegamento c = new Collegamento(delegate() { if (Pagine.Apri(chi)) Riduci(); });
            c.Sottolinea = sottolinea;
            collegamenti.Add(c);
            return c.Corpo;
        }

        // Un nome: cliccabile se il gioco ha dato la sua pagina, altrimenti solo testo.
        VisualElement Nominato(Label testo, string nome, TypedValue chi)
        {
            if (chi == null || nome.IndexOf('<') >= 0) return testo;
            VisualElement v = Cliccabile(chi, delegate(bool si) { testo.text = si ? "<u>" + nome + "</u>" : nome; });
            v.style.alignItems = new StyleEnum<Align>(Align.Center);
            v.Add(testo);
            return v;
        }

        internal void Elimina()
        {
            if (corpo != null) corpo.RemoveFromHierarchy();
            corpo = null;
            tasti.Clear();
            collegamenti.Clear();
        }

        // Se il gioco cambia schermata si riaggancia da sola.
        internal void Aggancia()
        {
            if (corpo != null && corpo.panel != null) return;
            UIDocument d = Schermo.Principale();
            if (d == null) return;
            VisualElement radice = d.rootVisualElement;
            FontDefinition carattere = Schermo.Carattere(radice, 0);
            corpo = !aperta ? Piccola() : vista == Codice ? SchermoCodice() : vista == Giocatore ? SchermoGiocatore() : Intera();
            corpo.name = Nome;
            corpo.style.position = new StyleEnum<Position>(Position.Absolute);
            corpo.style.right = Pezzi.Px(24);
            corpo.style.bottom = Pezzi.Px(24);
            if (carattere != null) corpo.style.unityFontDefinition = new StyleFontDefinition(carattere);
            radice.Add(corpo);
            corpo.BringToFront();
        }

        internal void Battito(int ora)
        {
            if (aperta && corpo != null)
            {
                // Un clic fuori dalla card la chiude. Va letto a ogni fotogramma.
                bool giu = Mouse.Giu;
                bool clic = giu && !premuto && UnityEngine.Application.isFocused;
                premuto = giu;
                if (clic && !corpo.hasHoverPseudoState) { Riduci(); return; }
            }
            if (ora - prossimoControllo < 0) return;
            prossimoControllo = ora + 100;
            if (corpo == null || corpo.panel == null) return;
            foreach (Tasto t in tasti) t.Battito(ora);
            foreach (Collegamento l in collegamenti) l.Battito();
            // Scaduto l'indirizzo il codice non serve piu': si torna alla card.
            if (aperta && vista == Codice && codice != null && !Condivisione.Attiva) { Indietro(); return; }
            if (!aperta || vista == Codice) return;
            if (LoghiPronti() > loghiMessi) { Aggiorna(); return; }
            // Solo il risultato si chiude da solo: le altre schermate si chiudono con un clic fuori.
            if (vista != Risultato) return;
            // Con il mouse sopra resta aperta.
            if (corpo.hasHoverPseudoState && scadenza - ora < DopoIlMouse) scadenza = ora + DopoIlMouse;
            if (ora - scadenza >= 0) Riduci();
        }

        int LoghiPronti()
        {
            return (Loghi.Pronto(p.IdCasa) ? 1 : 0) + (Loghi.Pronto(p.IdOspiti) ? 1 : 0) + (Loghi.Pronto(-p.IdComp) ? 1 : 0)
                + (Loghi.Pronto(Loghi.Volto(p.IdMigliore)) ? 1 : 0);
        }

        VisualElement Piccola()
        {
            // Il contorno bianco del logo fa da bordo alla capsula.
            Tasto tasto = new Tasto(Pezzi.Figura(Icone.Prendi("capsule"), 72, 30), "Open card", 72, 30, Pezzi.Fondo, Apri);
            tasti.Add(tasto);
            return tasto.Corpo;
        }

        const int Larga = 360, Alta = 450, Trama = 800, Testa = 64, Fascia = 132, Logo = 84, AltaRiga = 21, Foto = 240, Riquadro = 86, AltoNome = 313, AltoRuolo = 342;

        VisualElement Intera()
        {
            loghiMessi = LoghiPronti();
            VisualElement c = Fondo();
            // Il colore della competizione copre tutta la card. La trama e' piu' alta: l'eccesso viene tagliato.
            Sfondo(c, "band", Trama);
            c.Add(Testata());
            c.Add(Punteggio());
            c.Add(Eventi());
            VisualElement piede = Piede();
            // Il QR subito dopo il logo, alto uguale, in tutte le card.
            Angolo(piede, new Tasto(Icone.Prendi("qr"), "Share", 22, 11, Pezzi.Velo, ApriCodice, true), Larga - 103, 20);
            c.Add(piede);
            return c;
        }

        // Stessa card, girata: il codice da inquadrare con il telefono.
        VisualElement SchermoCodice()
        {
            VisualElement c = Fondo();
            VisualElement testa = Centrata(Testa);
            testa.Add(Pezzi.Etichetta("Share", 17, Pezzi.Chiaro, Caratteri.Piccolo));
            Angolo(testa, new Tasto(Icone.Prendi("back"), "Back", 22, 11, Pezzi.FondoTasto, Indietro, true), Larga - 42, 21);
            c.Add(testa);

            VisualElement centro = Pezzi.Scatola();
            centro.style.flexGrow = new StyleFloat(1f);
            centro.style.alignItems = new StyleEnum<Align>(Align.Center);
            centro.style.justifyContent = new StyleEnum<Justify>(Justify.Center);
            if (codice != null)
            {
                centro.Add(Pezzi.Figura(codice, 240));
                Label a = Pezzi.Etichetta("Scan with your phone", 17, Pezzi.Chiaro, Caratteri.Piccolo);
                a.style.marginTop = Pezzi.Px(18);
                centro.Add(a);
                Label b = Pezzi.Etichetta("It must be on the same Wi-Fi as this PC", 13, Pezzi.Grigio, Caratteri.Medio);
                b.style.marginTop = Pezzi.Px(4);
                centro.Add(b);
            }
            else centro.Add(Pezzi.Etichetta("No local network found", 17, Pezzi.Chiaro, Caratteri.Piccolo));
            c.Add(centro);
            c.Add(Piede());
            return c;
        }

        // Il migliore in campo: foto grande, nome e voto.
        VisualElement SchermoGiocatore()
        {
            loghiMessi = LoghiPronti();
            VisualElement c = Fondo();
            // Il colore della competizione, scurito e inciso.
            Sfondo(c, "incisione", Alta);
            UnityEngine.Texture2D club = Loghi.Immagine(p.ClubMigliore), comp = Loghi.Immagine(-p.IdComp), volto = Loghi.Immagine(Loghi.Volto(p.IdMigliore));
            Posa(c, Pezzi.Figura(Icone.Prendi("lamina"), 192, 206), 84, Riquadro);
            // Il taglio del collo coincide con il bordo basso del riquadro; la testa esce sopra.
            if (volto != null) Posa(c, Pezzi.Figura(volto, Foto), (Larga - Foto) / 2, Riquadro + 206 - Foto);
            else
            {
                // Senza la foto, la sagoma di FM.
                UnityEngine.Texture2D sagoma = Loghi.Sagoma();
                if (sagoma != null) Posa(c, Pezzi.Figura(sagoma, Foto), (Larga - Foto) / 2, Riquadro + 206 - Foto);
            }

            // Competizione e squadra, larghi quanto il logo del plugin e centrati tra il bordo della card e il riquadro.
            int sotto = Riquadro;
            if (comp != null) { Posa(c, Pezzi.Figura(comp, 53), 15.5f, sotto); sotto += 67; }
            if (club != null) Posa(c, Pezzi.Figura(club, 53), 15.5f, sotto);

            // Il voto viene prima di testi e pulsanti, che gli restano sopra.
            Voto(c);

            VisualElement testa = Centrata(Testa);
            Label titolo = Pezzi.Etichetta("PLAYER OF THE MATCH", 11, Pezzi.OroPiatto, Caratteri.Piccolo);
            titolo.style.letterSpacing = Pezzi.Px(1.76f);
            titolo.style.marginLeft = Pezzi.Px(1.76f);
            testa.Add(titolo);
            Angolo(testa, new Tasto(Icone.Prendi("back"), "Back", 22, 11, Pezzi.VeloChiaro, Indietro, true), Larga - 42, 21);
            c.Add(testa);

            // I nomi molto lunghi si stringono per restare su una riga.
            float grande = p.Migliore.Length > 28 ? 22f * 28 / p.Migliore.Length : 22f, piccolo = grande * 18 / 22;
            // Le maiuscole iniziano a 0,3 del corpo.
            VisualElement centro = RigaCentrale(AltoNome - grande * 0.3f), nome = null;
            // Due corpi diversi: una riga unica, invece di due sottolineature. C'e' sempre, ma si vede solo col mouse sopra.
            UnityEngine.Color niente = new UnityEngine.Color(0f, 0f, 0f, 0f);
            nome = p.ChiMigliore == null ? Pezzi.Scatola()
                : Cliccabile(p.ChiMigliore, delegate(bool si) { nome.style.borderBottomColor = new StyleColor(si ? Pezzi.Avorio : niente); });
            centro.Add(nome);
            Pezzi.Riga(nome);
            nome.style.alignItems = new StyleEnum<Align>(Align.FlexEnd);
            if (p.ChiMigliore != null)
            {
                nome.style.borderBottomWidth = new StyleFloat(1f);
                nome.style.borderBottomColor = new StyleColor(niente);
            }
            // Il nome un po' piu' piccolo del cognome, sulla stessa linea di base. Chi ha un nome solo lo tiene grande.
            int spazio = p.Migliore.IndexOf(' ');
            if (spazio > 0)
            {
                Label primo = Pezzi.Etichetta(p.Migliore.Substring(0, spazio), 18, Pezzi.Avorio, Caratteri.Medio);
                primo.style.fontSize = Pezzi.Px(piccolo);
                primo.style.marginRight = Pezzi.Px(5);
                primo.style.marginBottom = Pezzi.Px((grande - piccolo) * 0.2f);
                nome.Add(primo);
            }
            Label cognome = Pezzi.Etichetta(p.Migliore.Substring(spazio + 1), 22, Pezzi.Avorio, Caratteri.Piccolo);
            cognome.style.fontSize = Pezzi.Px(grande);
            nome.Add(cognome);
            c.Add(centro);
            // Il ruolo come lo scrive FM, nella lingua del gioco. Resta sopra il voto.
            if (p.Ruolo.Length > 0)
            {
                VisualElement sottoNome = RigaCentrale(AltoRuolo - 12 * 0.3f);
                Label ruolo = Pezzi.Etichetta(p.Ruolo, 12, Pezzi.OroPiatto, Caratteri.Medio);
                if (p.Ruolo.Length > 34) ruolo.style.fontSize = Pezzi.Px(12f * 34 / p.Ruolo.Length);
                sottoNome.Add(ruolo);
                c.Add(sottoNome);
            }

            VisualElement vuoto = Pezzi.Scatola();
            vuoto.style.flexGrow = new StyleFloat(1f);
            c.Add(vuoto);
            VisualElement piede = Piede();
            Angolo(piede, new Tasto(Icone.Prendi("qr"), "Share", 22, 11, Pezzi.VeloChiaro, ApriCodice, true), Larga - 103, 20);
            c.Add(piede);
            return c;
        }

        // Voto a pennarello, inclinato di 9 gradi e un po' tagliato dal bordo. Ogni cifra e' un'immagine gia' inclinata
        // di 126x132 con l'origine in 18,120; qui si calcola solo dove cade ognuna. Stessi conti in web\card.html.
        void Voto(VisualElement c)
        {
            const string segni = "0123456789.";
            float[] passi = { 0.687f, 0.322f, 0.65f, 0.562f, 0.582f, 0.58f, 0.501f, 0.576f, 0.537f, 0.529f, 0.229f };
            string voto = p.Voto.Replace(',', '.');
            float largo = 0f;
            foreach (char k in voto) if (segni.IndexOf(k) >= 0) largo += (passi[segni.IndexOf(k)] - 0.03f) * 128f;
            float x = -largo;
            double giro = -9 * Math.PI / 180;
            foreach (char k in voto)
            {
                int i = segni.IndexOf(k);
                if (i < 0) continue;
                Image cifra = Pezzi.Figura(Icone.Prendi("voto" + (k == '.' ? "p" : k.ToString())), 126, 132);
                Posa(c, cifra, 0, 0);
                cifra.style.left = Pezzi.Px((float)(373 + x * Math.Cos(giro) + 13.3 * Math.Sin(giro)) - 18f);
                cifra.style.top = Pezzi.Px((float)(444 + x * Math.Sin(giro) - 13.3 * Math.Cos(giro)) - 120f);
                x += (passi[i] - 0.03f) * 128f;
            }
        }

        // Riga larga quanto la card, con il contenuto al centro.
        static VisualElement RigaCentrale(float sopra)
        {
            VisualElement v = Pezzi.Scatola();
            Pezzi.Riga(v);
            v.style.justifyContent = new StyleEnum<Justify>(Justify.Center);
            v.style.position = new StyleEnum<Position>(Position.Absolute);
            v.style.left = Pezzi.Px(0);
            v.style.top = Pezzi.Px(sopra);
            v.style.width = Pezzi.Px(Larga);
            return v;
        }

        static void Posa(VisualElement v, Image i, float sinistra, float sopra)
        {
            i.style.position = new StyleEnum<Position>(Position.Absolute);
            i.style.left = Pezzi.Px(sinistra);
            i.style.top = Pezzi.Px(sopra);
            v.Add(i);
        }

        // Colore della competizione con sopra trama e luci.
        void Sfondo(VisualElement v, string trama, int alta)
        {
            v.style.backgroundColor = new StyleColor(Tinta.Fascia(p.Colore));
            Posa(v, Pezzi.Figura(Icone.Prendi(trama), Larga, alta), 0, 0);
        }

        static VisualElement Fondo()
        {
            VisualElement c = Pezzi.Scatola();
            // Qui il mouse conta: evita clic su cio' che sta sotto la card.
            c.pickingMode = PickingMode.Position;
            c.style.width = Pezzi.Px(Larga);
            c.style.minHeight = Pezzi.Px(Alta);
            Pezzi.Raggio(c.style, 16);
            // Gli sfondi arrivano al bordo: si tagliano sugli angoli tondi.
            c.style.overflow = new StyleEnum<Overflow>(Overflow.Hidden);
            c.style.backgroundColor = new StyleColor(Pezzi.Fondo);
            return c;
        }

        void Angolo(VisualElement v, Tasto t, int destra, int sopra)
        {
            tasti.Add(t);
            t.Corpo.style.position = new StyleEnum<Position>(Position.Absolute);
            t.Corpo.style.right = Pezzi.Px(destra);
            t.Corpo.style.top = Pezzi.Px(sopra);
            v.Add(t.Corpo);
        }

        static VisualElement Centrata(int alta)
        {
            VisualElement v = Pezzi.Scatola();
            Pezzi.Riga(v);
            v.style.justifyContent = new StyleEnum<Justify>(Justify.Center);
            v.style.height = Pezzi.Px(alta);
            v.style.flexShrink = new StyleFloat(0f);
            return v;
        }

        VisualElement Testata()
        {
            // Logo e nome centrati insieme; ai lati resta il posto dei pulsanti.
            VisualElement v = Centrata(Testa);
            UnityEngine.Texture2D logo = Loghi.Immagine(-p.IdComp);
            if (logo != null) v.Add(Pezzi.Figura(logo, 38));
            if (p.Competizione.Length > 0)
            {
                Label nome = Pezzi.Etichetta(p.Competizione, 17, Pezzi.Chiaro, Caratteri.Piccolo);
                nome.style.maxWidth = Pezzi.Px(logo != null ? 204 : 252);
                nome.style.whiteSpace = new StyleEnum<WhiteSpace>(WhiteSpace.Normal);
                if (logo != null) nome.style.marginLeft = Pezzi.Px(10);
                v.Add(nome);
            }
            // La stella sta dove nelle altre schermate c'e' "indietro".
            if (p.Migliore.Length > 0 && p.Voto.Length > 0)
                Angolo(v, new Tasto(Icone.Prendi("star"), "Player of the match", 22, 12, Pezzi.Velo, ApriGiocatore, true), Larga - 42, 21);
            Angolo(v, new Tasto(Icone.Chiudi, "Close", 22, 10, Pezzi.Velo, Riduci), 20, 21);
            return v;
        }

        VisualElement Punteggio()
        {
            VisualElement v = Centrata(Fascia);
            // Alza il blocco di 6: stesso spazio dal logo della competizione e dalla riga degli eventi.
            v.style.paddingBottom = Pezzi.Px(12);
            // Se un nome va a capo, anche l'altro riserva due righe: i loghi restano allineati.
            int righe = Math.Max(p.NomeCasa.Length, p.NomeOspiti.Length) > 15 ? 2 : 1;
            v.Add(Squadra(p.NomeCasa, p.IdCasa, righe, p.ChiCasa));
            VisualElement centro = Pezzi.Scatola();
            centro.style.width = Pezzi.Px(128);
            // Le cifre hanno spazio vuoto sotto: cosi' il blocco e' centrato a occhio.
            centro.style.paddingTop = Pezzi.Px(9);
            centro.style.alignItems = new StyleEnum<Align>(Align.Center);
            centro.Add(Pezzi.Etichetta("Full Time", 15, Pezzi.Tenue, Caratteri.Medio));
            Label n = Pezzi.Etichetta(p.GolCasa + " - " + p.GolOspiti, 62, Pezzi.Chiaro, Caratteri.Punteggio);
            n.style.marginTop = Pezzi.Px(-6);
            centro.Add(n);
            bool prima = true;
            foreach (string nota in p.Note())
            {
                Label x = Pezzi.Etichetta(nota, 12, Pezzi.Chiaro, Caratteri.Piccolo);
                if (prima) x.style.marginTop = Pezzi.Px(-4);
                prima = false;
                centro.Add(x);
            }
            v.Add(centro);
            v.Add(Squadra(p.NomeOspiti, p.IdOspiti, righe, p.ChiOspiti));
            return v;
        }

        // Logo e nome sotto. Senza il pacchetto dei loghi resta il nome, piu' grande.
        VisualElement Squadra(string nome, long id, int righe, TypedValue chi)
        {
            VisualElement v = Pezzi.Scatola();
            v.style.width = Pezzi.Px(114);
            v.style.alignItems = new StyleEnum<Align>(Align.Center);
            UnityEngine.Texture2D logo = Loghi.Immagine(id);
            Label l = Pezzi.Etichetta(nome, logo != null ? 13 : 17, Pezzi.Chiaro, Caratteri.Piccolo);
            l.style.maxWidth = Pezzi.Px(114);
            l.style.whiteSpace = new StyleEnum<WhiteSpace>(WhiteSpace.Normal);
            l.style.unityTextAlign = new StyleEnum<UnityEngine.TextAnchor>(UnityEngine.TextAnchor.UpperCenter);
            if (logo != null)
            {
                v.style.paddingTop = Pezzi.Px(2);
                v.Add(Pezzi.Figura(logo, Logo));
                l.style.marginTop = Pezzi.Px(6);
                l.style.minHeight = Pezzi.Px(16 * righe);
            }
            v.Add(Nominato(l, nome, chi));
            return v;
        }

        // Gol e cartellini in ordine di minuto. Piu' gol dello stesso giocatore stanno in una riga sola, senza assist.
        List<Voce> Voci()
        {
            List<Voce> voci = new List<Voce>();
            List<Rete> reti = new List<Rete>();
            if (p.MarcatoriSicuri) reti.AddRange(p.Reti);
            reti.Sort(delegate(Rete x, Rete y) { return Ordine(x.Minuto).CompareTo(Ordine(y.Minuto)); });
            foreach (Rete r in reti)
            {
                string icona = r.Autogol ? "owngoal" : "goal", nome = r.Nome + (r.Autogol ? " (OG)" : ""), tempo = Tempo(r.Minuto) + (r.Rigore ? " (P)" : "");
                bool casa = r.Casa;
                Voce gia = voci.Find(delegate(Voce x) { return x.Icona == icona && x.Nome == nome && x.Casa == casa; });
                if (gia == null) { Inserisci(voci, icona, nome, r.Minuto, tempo, r.Assist, casa, r.Chi, r.ChiAssist); continue; }
                gia.Minuto += ", " + tempo;
                gia.Assist = "";
            }
            foreach (Cartellino c in p.Cartellini)
                Inserisci(voci, c.Rosso ? "red" : "yellow", c.Nome, c.Minuto, Tempo(c.Minuto), "", c.Casa, c.Chi, null);
            return voci;
        }

        static string Tempo(string minuto) { return minuto.Length > 0 ? minuto + "'" : ""; }

        VisualElement Eventi()
        {
            VisualElement v = Pezzi.Scatola();
            // Occupa lo spazio libero: il logo resta in fondo alla card.
            v.style.flexGrow = new StyleFloat(1f);
            v.style.paddingLeft = Pezzi.Px(20); v.style.paddingRight = Pezzi.Px(20);
            v.style.paddingBottom = Pezzi.Px(8);
            List<Voce> voci = Voci();
            // Riga sottile tra le squadre e gli eventi; senza eventi non serve.
            if (voci.Count > 0)
            {
                VisualElement riga = Pezzi.Scatola();
                riga.style.height = Pezzi.Px(1);
                riga.style.flexShrink = new StyleFloat(0f);
                riga.style.marginBottom = Pezzi.Px(9);
                riga.style.backgroundColor = new StyleColor(new UnityEngine.Color(1f, 1f, 1f, 0.25f));
                v.Add(riga);
            }
            foreach (Voce x in voci) v.Add(RigaEvento(x));
            return v;
        }

        // "45+2" viene dopo "45" e prima di "46".
        static int Ordine(string minuto)
        {
            string[] m = minuto.Split('+');
            int a, b = 0;
            if (!int.TryParse(m[0], out a)) a = 999;
            if (m.Length > 1) int.TryParse(m[1], out b);
            return a * 100 + b;
        }

        // A parita' di minuto resta l'ordine di arrivo.
        static void Inserisci(List<Voce> voci, string icona, string nome, string minuto, string tempo, string assist, bool casa, TypedValue chi, TypedValue chiAssist)
        {
            Voce v = new Voce();
            v.Chi = chi; v.ChiAssist = chiAssist;
            v.Ordine = Ordine(minuto);
            v.Icona = icona; v.Nome = nome; v.Minuto = tempo; v.Assist = assist; v.Casa = casa;
            int i = voci.Count;
            while (i > 0 && voci[i - 1].Ordine > v.Ordine) i--;
            voci.Insert(i, v);
        }

        // Casa: icona, minuto, nome, assist. Ospiti: lo stesso ordine allo specchio.
        VisualElement RigaEvento(Voce x)
        {
            const string autogol = " (OG)";
            VisualElement v = Pezzi.Scatola();
            Pezzi.Riga(v);
            v.style.height = Pezzi.Px(AltaRiga);
            v.style.justifyContent = new StyleEnum<Justify>(x.Casa ? Justify.FlexStart : Justify.FlexEnd);
            // Si sottolinea solo il nome, non il minuto o la sigla dell'autogol.
            bool og = x.Nome.EndsWith(autogol);
            string nome = og ? x.Nome.Substring(0, x.Nome.Length - autogol.Length) : x.Nome;
            Image figura = Pezzi.Figura(Icone.Prendi(x.Icona), 15);
            Label tempo = Pezzi.Etichetta(x.Minuto, 14, Pezzi.Chiaro, Caratteri.Medio);
            Label testo = Pezzi.Etichetta(nome, 14, Pezzi.Chiaro, Caratteri.Medio);
            Label sigla = og ? Pezzi.Etichetta("(OG)", 14, Pezzi.Chiaro, Caratteri.Medio) : null;
            // Uno spazio largo quanto quello del carattere.
            if (sigla != null) sigla.style.marginLeft = Pezzi.Px(2.8f);
            if (x.Casa)
            {
                figura.style.marginRight = Pezzi.Px(6);
                v.Add(figura);
                if (x.Minuto.Length > 0) { tempo.style.marginRight = Pezzi.Px(2.8f); v.Add(tempo); }
                v.Add(Nominato(testo, nome, x.Chi));
                if (sigla != null) v.Add(sigla);
                if (x.Assist.Length == 0) return v;
                Image scarpa = Pezzi.Figura(Icone.Prendi("assist"), 10);
                scarpa.style.marginLeft = Pezzi.Px(10); scarpa.style.marginRight = Pezzi.Px(4);
                v.Add(scarpa);
                v.Add(Nominato(Pezzi.Etichetta(x.Assist, 11, Pezzi.Tenue, Caratteri.Medio), x.Assist, x.ChiAssist));
                return v;
            }
            if (x.Assist.Length > 0)
            {
                Image scarpa = Pezzi.Figura(Icone.Prendi("assist"), 10);
                scarpa.style.marginLeft = Pezzi.Px(4); scarpa.style.marginRight = Pezzi.Px(10);
                v.Add(Nominato(Pezzi.Etichetta(x.Assist, 11, Pezzi.Tenue, Caratteri.Medio), x.Assist, x.ChiAssist));
                v.Add(scarpa);
            }
            v.Add(Nominato(testo, nome, x.Chi));
            if (sigla != null) v.Add(sigla);
            if (x.Minuto.Length > 0) { tempo.style.marginLeft = Pezzi.Px(2.8f); v.Add(tempo); }
            figura.style.marginLeft = Pezzi.Px(6);
            v.Add(figura);
            return v;
        }

        static VisualElement Piede()
        {
            // In basso a sinistra, allineato alle icone degli eventi. Sopra il logo, piccolo, il numero di versione.
            VisualElement v = Centrata(58);
            v.style.justifyContent = new StyleEnum<Justify>(Justify.FlexStart);
            v.style.paddingLeft = Pezzi.Px(20);
            v.style.paddingTop = Pezzi.Px(20);
            v.style.paddingBottom = Pezzi.Px(16);
            v.Add(Pezzi.Figura(Icone.Prendi("capsule"), 53, 22));
            Label l = Pezzi.Etichetta("v" + Plugin.Versione, 10, Pezzi.FirmaChiara, Caratteri.Piccolo);
            l.style.position = new StyleEnum<Position>(Position.Absolute);
            l.style.left = Pezzi.Px(20);
            l.style.top = Pezzi.Px(4);
            l.style.width = Pezzi.Px(53);
            l.style.unityTextAlign = new StyleEnum<UnityEngine.TextAnchor>(UnityEngine.TextAnchor.UpperCenter);
            v.Add(l);
            return v;
        }
    }
}

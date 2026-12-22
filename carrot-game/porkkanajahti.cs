using System;
using System.Collections.Generic;
using Jypeli;
using Jypeli.Assets;
using Jypeli.Controls;
using Jypeli.Widgets;

namespace porkkanajahti;

/// @author Henriikka mikkonen
/// @version 09.04.2024
/// <summary>
/// 
/// </summary>
public class porkkanajahti : PhysicsGame
{
    /// <summary>
    /// pelaajan liikkumisnopeus
    /// </summary>
    private const double NOPEUS = 200;

    /// <summary>
    /// pelaajan hyppynopeus
    /// </summary>
    private const double HYPPYNOPEUS = 750;

    /// <summary>
    /// ruudun koko
    /// </summary>
    private const int RUUDUN_KOKO = 35;

    /// <summary>
    /// pelin pelaaja, jota ohjataan
    /// </summary>
    private PlatformCharacter pelaaja1;

    /// <summary>
    /// pelaajan kuva
    /// </summary>
    private Image pelaajanKuva = LoadImage("pertti.png");

    /// <summary>
    /// pelissä kerättävän porkkanan kuva
    /// </summary>
    private Image porkkanaKuva = LoadImage("carrot.png");

    /// <summary>
    /// pelissä olevien maablokkejen kuva
    /// </summary>
    private Image MaanKuva = LoadImage("maa.png");

    /// <summary>
    /// ääni, joka kuuluu törmäyksessä
    /// </summary>
    private SoundEffect maaliAani = LoadSoundEffect("maali.wav");

    /// <summary>
    /// pistelaskuri, joka laskee kerättyjen objektien määrän
    /// </summary>
    private IntMeter pistelaskuri;


    /// <summary>
    /// pääohjelma, joka aloittaa pelin ja kutsuu pelin alkamiseen tarvittavia aliohjelmia
    /// </summary>
    public override void Begin()
    {
        Gravity = new Vector(0, -1000);
        LuoKentta();
        LisaaNappaimet();
        LisaaLaskuri();
        Camera.Follow(pelaaja1);
        Camera.ZoomFactor = 1.2;
        Camera.StayInLevel = true;
        MasterVolume = 0.5;
    }


    /// <summary>
    /// aliohjelma, joka luo kentän ja laittaa maan, porkkanat ja pelaajan oikeisiin kohtiin
    /// eli kutsuu tietyissä kohdissa tiettyä aliohejlmaa.
    /// </summary>
    /// <returns></returns>
    private void LuoKentta()
    {
        TileMap kentta = TileMap.FromLevelAsset("kentta1.txt");
        kentta.SetTileMethod('#', LisaaMaa);
        kentta.SetTileMethod('*', LisaaPorkkana);
        kentta.SetTileMethod('N', LisaaPelaaja);
        kentta.Execute(RUUDUN_KOKO, RUUDUN_KOKO);
        Level.CreateBorders();
        Level.Background.CreateGradient(Color.DarkBrown, Color.Brown);
    }


    /// <summary>
    /// aliohjelma, joka luo maa blokit ja palauttaa ne
    /// </summary>
    /// <param name="paikka"></param>
    /// <param name="leveys"></param>
    /// <param name="korkeus"></param>
    private void LisaaMaa(Vector paikka, double leveys, double korkeus)
    {
        PhysicsObject maa = PhysicsObject.CreateStaticObject(leveys, korkeus);
        maa.Position = paikka;
        maa.Image = MaanKuva;
        Add(maa);
    }


    /// <summary>
    /// aliohjelma, joka luo pelissä kerättävät porkkanat ja palauttaa ne
    /// </summary>
    /// <param name="paikka"></param>
    /// <param name="leveys"></param>
    /// <param name="korkeus"></param>
    private void LisaaPorkkana(Vector paikka, double leveys, double korkeus)
    {
        PhysicsObject porkkana = PhysicsObject.CreateStaticObject(leveys, korkeus);
        porkkana.IgnoresCollisionResponse = true;
        porkkana.Position = paikka;
        porkkana.Image = porkkanaKuva;
        porkkana.Tag = "porkkana";
        Add(porkkana);
    }


    /// aliohjelma, joka luo pelaajan ja palauttaa sen
    /// <param name="paikka"></param>
    /// <param name="leveys"></param>
    /// <param name="korkeus"></param>
    private void LisaaPelaaja(Vector paikka, double leveys, double korkeus)
    {
        pelaaja1 = new PlatformCharacter(leveys, korkeus);
        pelaaja1.Position = paikka;
        pelaaja1.Mass = 4.0;
        pelaaja1.Image = pelaajanKuva;
        AddCollisionHandler(pelaaja1, "porkkana", KeraaPorkkana);
        Add(pelaaja1);
    }


    /// <summary>
    /// aliohjelma, joka luo pelissä kerättävät porkkanat ja palauttaa ne
    /// </summary>
    private void LisaaNappaimet()
    {
        Keyboard.Listen(Key.F1, ButtonState.Pressed, ShowControlHelp, "Näytä ohjeet");
        Keyboard.Listen(Key.Escape, ButtonState.Pressed, ConfirmExit, "Lopeta peli");

        Keyboard.Listen(Key.Left, ButtonState.Down, Liikuta, "Liikkuu vasemmalle", pelaaja1, -NOPEUS);
        Keyboard.Listen(Key.Right, ButtonState.Down, Liikuta, "Liikkuu vasemmalle", pelaaja1, NOPEUS);
        Keyboard.Listen(Key.Up, ButtonState.Pressed, Hyppaa, "Pelaaja hyppää", pelaaja1, HYPPYNOPEUS);

        ControllerOne.Listen(Button.Back, ButtonState.Pressed, Exit, "Poistu pelistä");

        ControllerOne.Listen(Button.DPadLeft, ButtonState.Down, Liikuta, "Pelaaja liikkuu vasemmalle", pelaaja1,
            -NOPEUS);
        ControllerOne.Listen(Button.DPadRight, ButtonState.Down, Liikuta, "Pelaaja liikkuu oikealle", pelaaja1, NOPEUS);
        ControllerOne.Listen(Button.A, ButtonState.Pressed, Hyppaa, "Pelaaja hyppää", pelaaja1, HYPPYNOPEUS);

        PhoneBackButton.Listen(ConfirmExit, "Lopeta peli");
    }


    /// <summary>
    /// aliohjelma, joka saa pelihahmon liikkumaan
    /// </summary>
    /// <param name="hahmo"></param>
    /// <param name="nopeus"></param>
    private void Liikuta(PlatformCharacter hahmo, double nopeus)
    {
        hahmo.Walk(nopeus);
    }


    /// <summary>
    /// aliohjelma, joka saa pelihahmon hyppäämään, kun se on staattisen olion päällä.
    /// </summary>
    /// <param name="hahmo"></param>
    /// <param name="nopeus"></param>
    private void Hyppaa(PlatformCharacter hahmo, double nopeus)
    {
        hahmo.Jump(nopeus);
    }


    /// <summary>
    /// aliohjelma, joka tuhoaa porkkanan, kun siihen törmätään ja lisää pistelaskurin arvoa yhdellä
    /// </summary>
    /// <param name="hahmo"></param>
    /// <param name="porkkana"></param>
    private void KeraaPorkkana(PhysicsObject hahmo, PhysicsObject porkkana)
    {
        maaliAani.Play();
        MessageDisplay.Add("hyvä!");
        porkkana.Destroy();
        pistelaskuri.Value += 1;
    }


    /// <summary>
    /// aliohjelma, joka luo pistelaskurin peliruudulle ja kutsuu toista aliohjelmaa,
    /// kun kaikki porkkanat on kerätty
    /// </summary>
    private void LisaaLaskuri()
    {
        pistelaskuri = new IntMeter(0);
        Label pistenaytto = new Label();
        pistenaytto.X = Screen.Left + 10;
        pistenaytto.Y = Screen.Top - 10;
        pistenaytto.TextColor = Color.Black;
        pistenaytto.Color = Color.White;
        pistenaytto.BindTo(pistelaskuri);
        pistenaytto.Title = "Porkkanat:";
        Add(pistenaytto);
        IntMeter keratytEsineet = new IntMeter(0);
        pistelaskuri.MaxValue = 16;
        pistelaskuri.UpperLimit += KaikkiKeratty;
    }


    /// <summary>
    /// aliohjelma, joka ilmoittaa pelin loppuneeksi ja kutsuu toista aliohjelmaa
    /// </summary>
    private void KaikkiKeratty()
    {
        MessageDisplay.Add("läpäisit pelin!");
        Loppu();
    }


    /// <summary>
    /// aliohjelma, joka antaa loppuvalikon pelin päätyttyä, jossa vaihtoehtoina aloittaa peli uudelleen tai poistua.
    /// </summary>
    private void Loppu()
    {
        string[] vaihtoehdot = { "Pelaa uudestaan", "Lopeta" };
        MultiSelectWindow loppuvalikko = new MultiSelectWindow("läpäisit pelin!", vaihtoehdot);
        loppuvalikko.AddItemHandler(0, AloitaAlusta);
        loppuvalikko.AddItemHandler(1, ConfirmExit);
        Add(loppuvalikko);
    }


    /// <summary>
    /// aliohjelma, joka laittaa pelin alkamaan alusta
    /// </summary>
    private void AloitaAlusta()
    {
        ClearAll();
        Gravity = new Vector(0, -1000);
        LuoKentta();
        LisaaNappaimet();
        LisaaLaskuri();
        Camera.Follow(pelaaja1);
        Camera.ZoomFactor = 1.2;
        Camera.StayInLevel = true;
        MasterVolume = 0.5;
    }


// taulukko/silmukka/funktio https://tim.jyu.fi/view/kurssit/tie/ohj1/2024k/demot/demo7#pituuksienKa
}
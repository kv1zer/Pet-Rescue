using UnityEngine;

namespace PetRescue
{
    public enum PetSpecies { Puppy, Cat, Bunny, Hedgehog, Bird, Chameleon, InkBlot }

    public enum PetState { Hidden, Found, Rescued }

    public enum PropKind { Box, Bush, Pillows, Bucket }

    /// <summary>Names, texts, voices and colours of every species, one row per <see cref="PetSpecies"/>.</summary>
    public static class PetInfo
    {
        static readonly (string Name, string Kind, bool Feminine, string Voice, Color Main, string Description)[] Rows =
        {
            ("Бублик", "Щенок", false, "bark", new Color(0.93f, 0.72f, 0.45f),
                "Весёлый щенок. Совсем не умеет прятаться, бродит по комнате и лает, когда скучает."),
            ("Мурка", "Кошка", true, "meow", new Color(0.98f, 0.6f, 0.3f),
                "Хитрая кошка. Прячется за коробками и убегает, если её спугнуть. Не устоит перед угощением."),
            ("Пуня", "Оленёнок пуду", false, "squeak", new Color(0.82f, 0.74f, 0.98f),
                "Крошечный оленёнок пуду. Скачет с места на место. Держи его в линзе!"),
            ("Шуршик", "Ондатрёнок", false, "sniff", new Color(0.55f, 0.4f, 0.3f),
                "Застенчивый ондатрёнок. Сидит в кусте и шуршит. Выходит только за яблоком."),
            ("Чирик", "Птичка", false, "chirp", new Color(0.3f, 0.7f, 0.98f),
                "Птичка-непоседа. Кружит под потолком и улетает, если подойти слишком близко."),
            ("Хамми", "Геккон", false, "croak", new Color(0.45f, 0.85f, 0.4f),
                "Геккон-невидимка. Его видно только в самом центре линзы."),
            ("Клякса", "Злодейка", true, "blot", new Color(0.2f, 0.12f, 0.3f),
                "Великая Клякса. Выпила краски из альбома и умеет телепортироваться."),
        };

        public const int SpeciesCount = 7;

        public static string Name(PetSpecies s) => Rows[(int)s].Name;
        public static string Kind(PetSpecies s) => Rows[(int)s].Kind;
        public static string Description(PetSpecies s) => Rows[(int)s].Description;
        public static string Voice(PetSpecies s) => Rows[(int)s].Voice;
        public static Color Main(PetSpecies s) => Rows[(int)s].Main;

        public static string FoundLine(PetSpecies s)
        {
            if (s == PetSpecies.InkBlot)
                return "Клякса попалась! Скорее коснись её!";
            bool she = Rows[(int)s].Feminine;
            return $"{Name(s)} {(she ? "проявилась" : "проявился")}! Коснись {(she ? "её" : "его")}, чтобы вернуть краски";
        }

        public static string RescuedLine(PetSpecies s) =>
            $"{Name(s)} снова {(Rows[(int)s].Feminine ? "цветная" : "цветной")}!";
    }
}

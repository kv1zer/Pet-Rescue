using System.Collections.Generic;
using UnityEngine;

namespace PetRescue
{
    public class ChapterDef
    {
        public string Title;
        public string[] Intro;
        public string[] Tips;
        public string[] Outro;
        public PetSpecies[] Pets;
        public PetSpecies[] Captives = new PetSpecies[0];
        public PropKind[] Props;
        public bool Boss;
        public int Treats = 3;
        public int Hints = 2;
        public float ThreeStarSeconds = 120f;
        public float TwoStarSeconds = 240f;
        public float MinArea = 1.2f;
    }

    /// <summary>The story: five chapters plus endless free play.</summary>
    public static class LevelDatabase
    {
        public const string Guide = "Кисточка";

        public static readonly ChapterDef[] Chapters =
        {
            new ChapterDef
            {
                Title = "Глава 1. Сбежавшие краски",
                Intro = new[]
                {
                    "Привет! Я Кисточка, волшебная кисть из альбома художницы Ани.",
                    "Случилась беда: Великая Клякса пролилась на альбом и выпила из рисунков все краски!",
                    "Нарисованные зверята испугались, выпрыгнули со страниц и разбежались по твоему дому.",
                    "Без красок они стали серыми и почти незаметными. Но теперь твой телефон — Волшебная Линза!",
                    "Сначала покажи мне комнату: медленно поводи телефоном над полом.",
                },
                Tips = new[]
                {
                    "Наведи кружок линзы на зверька и подержи, пока он не проявится",
                    "Шкала внизу подскажет: тепло или холодно",
                    "Прислушайся: зверята издают звуки",
                },
                Outro = new[]
                {
                    "Ура! Бублик и Мурка снова цветные!",
                    "Но в доме прячется кто-то ещё. Слышишь писк?",
                },
                Pets = new[] { PetSpecies.Puppy, PetSpecies.Cat },
                Props = new[] { PropKind.Box },
                Treats = 3, Hints = 3,
                ThreeStarSeconds = 90f, TwoStarSeconds = 200f,
                MinArea = 0.8f,
            },
            new ChapterDef
            {
                Title = "Глава 2. Прятки",
                Intro = new[]
                {
                    "Зверята обожают прятки. Мурка снова забралась за коробку!",
                    "Если кто-то спрятался, обойди укрытие или брось угощение: голодный зверёк выйдет сам.",
                    "А оленёнок Пуня всё время скачет. Держи его в линзе, пока он не проявится.",
                },
                Tips = new[]
                {
                    "«Угощение» бросает яблоко туда, куда смотрит линза",
                    "Коснись укрытия, чтобы проверить, нет ли там кого-то",
                    "Укрытие можно передвинуть пальцем, повернуть двумя пальцами и увеличить щипком",
                },
                Outro = new[]
                {
                    "Отлично! Из тебя вышел настоящий мастер пряток.",
                    "Но из кустов доносится странное пыхтение…",
                },
                Pets = new[] { PetSpecies.Cat, PetSpecies.Bunny, PetSpecies.Puppy },
                Props = new[] { PropKind.Box, PropKind.Pillows },
                Treats = 3, Hints = 2,
                ThreeStarSeconds = 150f, TwoStarSeconds = 300f,
            },
            new ChapterDef
            {
                Title = "Глава 3. Шорох в кустах",
                Intro = new[]
                {
                    "Слышишь шорох? Ондатрёнок Шуршик засел в кусте и не хочет выходить.",
                    "Ондатры обожают яблоки. Брось угощение рядом с кустом.",
                    "А птичка Чирик кружит под потолком. Смотри выше и не подходи резко, а то спугнёшь!",
                },
                Tips = new[]
                {
                    "Шуршик выйдет из куста только ради яблока",
                    "Чирик летает высоко: подними телефон",
                },
                Outro = new[]
                {
                    "Шуршик и Чирик дома!",
                    "Остался самый хитрый беглец: его ещё никто никогда не видел…",
                },
                Pets = new[] { PetSpecies.Hedgehog, PetSpecies.Bird, PetSpecies.Bunny, PetSpecies.Cat },
                Props = new[] { PropKind.Bush, PropKind.Box, PropKind.Bucket },
                Treats = 4, Hints = 2,
                ThreeStarSeconds = 200f, TwoStarSeconds = 360f,
            },
            new ChapterDef
            {
                Title = "Глава 4. Невидимка",
                Intro = new[]
                {
                    "Геккон Хамми потерял все краски и стал совсем невидимым.",
                    "Его видно только в самом центре линзы. Медленно осматривай комнату…",
                    "Если коснуться невидимки, он ойкнет и выдаст себя.",
                },
                Tips = new[]
                {
                    "Хамми виден только в центре линзы",
                    "Ищи слабые искорки: так мерцает невидимка",
                },
                Outro = new[]
                {
                    "Хамми снова яркий!",
                    "Но посмотри: по полу тянутся чёрные пятна… Клякса где-то рядом.",
                },
                Pets = new[] { PetSpecies.Chameleon, PetSpecies.Bird, PetSpecies.Hedgehog, PetSpecies.Cat, PetSpecies.Puppy },
                Props = new[] { PropKind.Bush, PropKind.Pillows, PropKind.Box },
                Treats = 4, Hints = 2,
                ThreeStarSeconds = 240f, TwoStarSeconds = 420f,
            },
            new ChapterDef
            {
                Title = "Глава 5. Великая Клякса",
                Intro = new[]
                {
                    "Это она, Великая Клякса! «Хи-хи, — булькает она, — все краски мои!»",
                    "Она держит в плену Пуню, Чирика и Хамми.",
                    "Поймай Кляксу в линзу, а когда она проявится — коснись её.",
                    "Каждый удар кистью освобождает одного пленника. Осторожно: Клякса умеет телепортироваться!",
                },
                Tips = new[]
                {
                    "Ударь Кляксу три раза",
                    "Освобождённых зверят тоже нужно спасти",
                },
                Outro = new[]
                {
                    "Бам! Клякса рассыпалась на тысячу цветных капель!",
                    "Альбом Ани снова яркий, а все зверята дома. Спасибо тебе, Спасатель!",
                    "Но капли красок разлетелись по всему дому… Загляни в «Свободную охоту»: вдруг кто-то ещё прячется!",
                },
                Pets = new[] { PetSpecies.Cat },
                Captives = new[] { PetSpecies.Bunny, PetSpecies.Bird, PetSpecies.Chameleon },
                Props = new[] { PropKind.Box, PropKind.Bush, PropKind.Pillows },
                Boss = true,
                Treats = 4, Hints = 3,
                ThreeStarSeconds = 240f, TwoStarSeconds = 420f,
                MinArea = 1.5f,
            },
        };

        static readonly PetSpecies[] FreePool =
        {
            PetSpecies.Puppy, PetSpecies.Cat, PetSpecies.Bunny,
            PetSpecies.Hedgehog, PetSpecies.Bird, PetSpecies.Chameleon,
        };

        public static ChapterDef CreateFreePlay(int run)
        {
            var rng = new System.Random(run * 7919 + System.Environment.TickCount);
            int count = Mathf.Min(4 + run / 3, 6);

            var pets = new List<PetSpecies>();
            for (int i = 0; i < count; i++)
                pets.Add(FreePool[rng.Next(FreePool.Length)]);

            var props = new List<PropKind> { PropKind.Box, PropKind.Pillows };
            if (pets.Contains(PetSpecies.Hedgehog))
                props.Add(PropKind.Bush);
            else
                props.Add(PropKind.Bucket);

            return new ChapterDef
            {
                Title = $"Свободная охота №{run + 1}",
                Intro = new[]
                {
                    "Новые капли красок разбежались по дому!",
                    $"Беглецов сегодня: {count}. Найди всех как можно быстрее.",
                },
                Tips = new string[0],
                Outro = new[] { "Отличная охота! Возвращайся ещё." },
                Pets = pets.ToArray(),
                Props = props.ToArray(),
                Treats = 4,
                Hints = 2,
                ThreeStarSeconds = 45f * count,
                TwoStarSeconds = 80f * count,
            };
        }
    }
}

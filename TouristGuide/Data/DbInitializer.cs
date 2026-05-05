using TouristGuide.Models;

namespace TouristGuide.Data;

public static class DbInitializer
{
    public static void Seed(TourismDbContext db)
    {
        db.Database.EnsureCreated();

        if (db.Cities.Any()) return;

        var moscow = new City
        {
            Name = "Москва",
            Region = "Москва",
            Population = 13_104_177,
            ShortDescription = "Столица России, крупнейший по численности населения город страны.",
            History = "Первое летописное упоминание — 1147 год. С XV века — центр Русского государства.",
            PhotoUrl = "/images/cities/moscow.jpg",
            CoatOfArmsUrl = "/images/coats/moscow.png",
            Attractions = new List<Attraction>
            {
                new()
                {
                    Name = "Красная площадь",
                    ShortDescription = "Главная площадь Москвы и России.",
                    History = "Сформирована в конце XV века. Включена в Список всемирного наследия ЮНЕСКО.",
                    PhotoUrl = "/images/attractions/red-square.jpg",
                    OpeningHours = "Круглосуточно",
                    AdmissionPrice = 0m
                },
                new()
                {
                    Name = "Третьяковская галерея",
                    ShortDescription = "Художественный музей с крупнейшей коллекцией русского изобразительного искусства.",
                    History = "Основана в 1856 году купцом П. М. Третьяковым.",
                    PhotoUrl = "/images/attractions/tretyakov.jpg",
                    OpeningHours = "Вт–Вс 10:00–18:00",
                    AdmissionPrice = 700m
                }
            }
        };

        var spb = new City
        {
            Name = "Санкт-Петербург",
            Region = "Санкт-Петербург",
            Population = 5_601_911,
            ShortDescription = "Северная столица России, культурный центр.",
            History = "Основан Петром I в 1703 году. Был столицей Российской империи 1712–1918.",
            PhotoUrl = "/images/cities/spb.jpg",
            CoatOfArmsUrl = "/images/coats/spb.png",
            Attractions = new List<Attraction>
            {
                new()
                {
                    Name = "Эрмитаж",
                    ShortDescription = "Один из крупнейших художественных музеев мира.",
                    History = "Основан Екатериной II в 1764 году.",
                    PhotoUrl = "/images/attractions/hermitage.jpg",
                    OpeningHours = "Вт, Чт, Сб, Вс 11:00–18:00; Ср, Пт 11:00–20:00",
                    AdmissionPrice = 500m
                },
                new()
                {
                    Name = "Петропавловская крепость",
                    ShortDescription = "Историческое ядро города.",
                    History = "Заложена в 1703 году.",
                    PhotoUrl = "/images/attractions/peter-paul.jpg",
                    OpeningHours = "Ежедневно 10:00–19:00",
                    AdmissionPrice = 600m
                }
            }
        };

        var kazan = new City
        {
            Name = "Казань",
            Region = "Республика Татарстан",
            Population = 1_318_604,
            ShortDescription = "Столица Татарстана, город слияния культур.",
            History = "Основана в начале XI века. Внесена в Список всемирного наследия ЮНЕСКО (Казанский Кремль).",
            PhotoUrl = "/images/cities/kazan.jpg",
            CoatOfArmsUrl = "/images/coats/kazan.png",
            Attractions = new List<Attraction>
            {
                new()
                {
                    Name = "Казанский Кремль",
                    ShortDescription = "Историко-архитектурный комплекс — объект ЮНЕСКО.",
                    History = "Возведён в XVI веке по приказу Ивана Грозного.",
                    PhotoUrl = "/images/attractions/kazan-kremlin.jpg",
                    OpeningHours = "Круглосуточно (территория)",
                    AdmissionPrice = 0m
                }
            }
        };

        db.Cities.AddRange(moscow, spb, kazan);
        db.SaveChanges();
    }
}

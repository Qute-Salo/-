using System;
using System.Collections.Generic;
using System.Linq;

namespace QualityControlApp
{
    // БАЗОВЫЕ КЛАССЫ ПРЕДМЕТНОЙ ОБЛАСТИ

    public class ProductDescription
    {
        public string Article { get; set; }
        public string Title { get; set; }
        public TimeSpan StandardTime { get; set; }
    }

    public class WorkLogEntry
    {
        public DateTime DateTime { get; set; }
        public string Description { get; set; }
        public string Responsible { get; set; }
        public TimeSpan TimeSpent { get; set; }
    }

    public class Product
    {
        public string SerialNumber { get; set; }
        public DateTime ReleaseDateTime { get; set; }
        public bool IsDefective { get; set; }
        public ProductDescription Description { get; set; }
        public List<WorkLogEntry> WorkLogEntries { get; set; }

        public Product()
        {
            WorkLogEntries = new List<WorkLogEntry>();
        }

        public TimeSpan GetTotalTimeSpent()
        {
            long totalTicks = 0;
            foreach (var entry in WorkLogEntries)
            {
                totalTicks += entry.TimeSpent.Ticks;
            }
            return TimeSpan.FromTicks(totalTicks);
        }
    }

    public class Batch
    {
        public string Barcode { get; set; }
        public DateTime ReleaseDate { get; set; }
        public List<Product> Products { get; set; }

        public Batch()
        {
            Products = new List<Product>();
        }
    }


    // НАСЛЕДОВАНИЕ И ПОЛИМОРФИЗМ


    // Базовый абстрактный класс для правил оценки (Паттерн Стратегия)
    public abstract class CategoryRule
    {
        public abstract int CategoryNumber { get; }

        // Главный метод, который должен быть переопределен в наследниках
        public abstract bool IsSatisfiedBy(Batch batch);

        // Вспомогательный метод: расчет процента брака
        protected double GetDefectRate(Batch batch)
        {
            if (batch.Products.Count == 0) return 0;
            int defectiveCount = batch.Products.Count(p => p.IsDefective);
            return (double)defectiveCount / batch.Products.Count * 100.0;
        }

        // Вспомогательный метод: расчет процента изделий в срок
        protected double GetOnTimeRate(Batch batch)
        {
            if (batch.Products.Count == 0) return 0;
            int onTimeCount = batch.Products.Count(p => p.GetTotalTimeSpent() <= p.Description.StandardTime);
            return (double)onTimeCount / batch.Products.Count * 100.0;
        }

        // Проверка времени переработок с учетом специфичных артикулов
        protected bool CheckOvertimeLimits(Batch batch, double defaultLimit, Dictionary<string, double> overrides)
        {
            // Отбираем только те изделия, которые изготавливались дольше норматива
            var delayedProducts = batch.Products.Where(p => p.GetTotalTimeSpent() > p.Description.StandardTime).ToList();

            if (delayedProducts.Count == 0) return true;

            // 1. Проверяем исключения (специфичные артикулы)
            foreach (var kvp in overrides)
            {
                string specificArticle = kvp.Key;
                double specificLimit = kvp.Value;

                var specificDelayed = delayedProducts.Where(p => p.Description.Article == specificArticle).ToList();
                if (specificDelayed.Count > 0)
                {
                    double avg = specificDelayed.Average(p => (p.GetTotalTimeSpent() - p.Description.StandardTime).TotalMinutes);
                    if (avg > specificLimit) return false; // Превышен лимит для конкретного артикула
                }
            }

            // 2. Проверяем все остальные задержанные изделия
            var otherDelayed = delayedProducts.Where(p => !overrides.ContainsKey(p.Description.Article)).ToList();
            if (otherDelayed.Count > 0)
            {
                double avg = otherDelayed.Average(p => (p.GetTotalTimeSpent() - p.Description.StandardTime).TotalMinutes);
                if (avg > defaultLimit) return false; // Превышен лимит для остальных изделий
            }

            return true;
        }
    }

    // Правило для 1-й категории
    public class Category1Rule : CategoryRule
    {
        public override int CategoryNumber { get { return 1; } }

        public override bool IsSatisfiedBy(Batch batch)
        {
            if (GetDefectRate(batch) > 3.0) return false;
            if (GetOnTimeRate(batch) < 80.0) return false;

            Dictionary<string, double> specificLimits = new Dictionary<string, double>();
            specificLimits.Add("SCOF-B1", 3.0);
            specificLimits.Add("SCOY-ME2", 4.0);

            return CheckOvertimeLimits(batch, 5.0, specificLimits);
        }
    }

    // Правило для 2-й категории
    public class Category2Rule : CategoryRule
    {
        public override int CategoryNumber { get { return 2; } }

        public override bool IsSatisfiedBy(Batch batch)
        {
            if (GetDefectRate(batch) > 5.0) return false;
            if (GetOnTimeRate(batch) < 75.0) return false;

            Dictionary<string, double> specificLimits = new Dictionary<string, double>();
            specificLimits.Add("WVP-B2", 4.0);

            return CheckOvertimeLimits(batch, 5.0, specificLimits);
        }
    }

    // Правило для 3-й категории
    public class Category3Rule : CategoryRule
    {
        public override int CategoryNumber { get { return 3; } }

        public override bool IsSatisfiedBy(Batch batch)
        {
            if (GetDefectRate(batch) > 6.0) return false;
            if (GetOnTimeRate(batch) < 75.0) return false;

            Dictionary<string, double> specificLimits = new Dictionary<string, double>();
            specificLimits.Add("WVP-B1", 4.0);

            return CheckOvertimeLimits(batch, 6.0, specificLimits);
        }
    }

    // Правило для 4-й категории
    public class Category4Rule : CategoryRule
    {
        public override int CategoryNumber { get { return 4; } }

        public override bool IsSatisfiedBy(Batch batch)
        {
            if (GetDefectRate(batch) > 8.0) return false;
            if (GetOnTimeRate(batch) < 60.0) return false;

            Dictionary<string, double> specificLimits = new Dictionary<string, double>();
            specificLimits.Add("WVTGN-MRL", 0.0); // 0 минут переработки (строго по нормативу)

            return CheckOvertimeLimits(batch, 6.0, specificLimits);
        }
    }

    // Класс-оценщик, использующий полиморфизм
    public class QualityEvaluator
    {
        private List<CategoryRule> _rules;

        public QualityEvaluator()
        {
            _rules = new List<CategoryRule>();
        }

        public void AddRule(CategoryRule rule)
        {
            _rules.Add(rule);
        }

        public int Evaluate(Batch batch)
        {
            if (batch.Products.Count == 0) return 5; // По умолчанию 5-я категория

            // Сортируем правила от 1 к 4
            var sortedRules = _rules.OrderBy(r => r.CategoryNumber);

            // Проверяем каждое правило. Благодаря полиморфизму, мы просто вызываем IsSatisfiedBy()
            foreach (var rule in sortedRules)
            {
                if (rule.IsSatisfiedBy(batch))
                {
                    return rule.CategoryNumber;
                }
            }

            return 5; 
        }
    }

    
    class Program
    {
        static void Main(string[] args)
        {
            // Настраиваем оценщик и загружаем в него правила
            QualityEvaluator evaluator = new QualityEvaluator();
            evaluator.AddRule(new Category1Rule());
            evaluator.AddRule(new Category2Rule());
            evaluator.AddRule(new Category3Rule());
            evaluator.AddRule(new Category4Rule());

         
            List<ProductDescription> catalog = new List<ProductDescription>();
            catalog.Add(new ProductDescription { Article = "A001", Title = "Втулка обычная", StandardTime = TimeSpan.FromMinutes(30) });
            catalog.Add(new ProductDescription { Article = "SCOF-B1", Title = "Муфта SCOF", StandardTime = TimeSpan.FromMinutes(45) });
            catalog.Add(new ProductDescription { Article = "SCOY-ME2", Title = "Шестерня SCOY", StandardTime = TimeSpan.FromMinutes(60) });
            catalog.Add(new ProductDescription { Article = "WVP-B2", Title = "Вал WVP-B2", StandardTime = TimeSpan.FromMinutes(20) });
            catalog.Add(new ProductDescription { Article = "WVP-B1", Title = "Вал WVP-B1", StandardTime = TimeSpan.FromMinutes(25) });
            catalog.Add(new ProductDescription { Article = "WVTGN-MRL", Title = "Подшипник WVTGN", StandardTime = TimeSpan.FromMinutes(15) });
            catalog.Add(new ProductDescription { Article = "C007", Title = "Корпус малый", StandardTime = TimeSpan.FromMinutes(120) });
            catalog.Add(new ProductDescription { Article = "C008", Title = "Корпус большой", StandardTime = TimeSpan.FromMinutes(180) });
            catalog.Add(new ProductDescription { Article = "D009", Title = "Крепление", StandardTime = TimeSpan.FromMinutes(10) });
            catalog.Add(new ProductDescription { Article = "D010", Title = "Штифт", StandardTime = TimeSpan.FromMinutes(5) });
            catalog.Add(new ProductDescription { Article = "E011", Title = "Пружина", StandardTime = TimeSpan.FromMinutes(12) });

            Console.WriteLine("=== Система оценки качества партий (Наследование и Полиморфизм) ===");

            Batch batch = new Batch();

            Console.Write("Введите штрих-код партии: ");
            batch.Barcode = Console.ReadLine();

            Console.Write("Введите дату выпуска партии (ГГГГ-ММ-ДД): ");
            DateTime releaseDate;
            DateTime.TryParse(Console.ReadLine(), out releaseDate);
            batch.ReleaseDate = releaseDate;

            while (true)
            {
                Console.WriteLine("\n--- Добавление нового изделия в партию ---");
                Product product = new Product();

                Console.Write("Серийный номер: ");
                product.SerialNumber = Console.ReadLine();

                Console.Write("Дата/время изготовления (ГГГГ-ММ-ДД ЧЧ:ММ): ");
                DateTime prodDate;
                DateTime.TryParse(Console.ReadLine(), out prodDate);
                product.ReleaseDateTime = prodDate;

                Console.Write("Изделие бракованное? (1 - да, 0 - нет): ");
                product.IsDefective = (Console.ReadLine() == "1");

                Console.WriteLine("Выберите номенклатуру:");
                for (int i = 0; i < catalog.Count; i++)
                {
                    Console.WriteLine(string.Format("{0}. {1} [{2}] (Норма: {3} мин)", i + 1, catalog[i].Title, catalog[i].Article, catalog[i].StandardTime.TotalMinutes));
                }

                Console.Write("Ваш выбор: ");
                int choice;
                if (int.TryParse(Console.ReadLine(), out choice) && choice > 0 && choice <= catalog.Count)
                {
                    product.Description = catalog[choice - 1];
                }
                else
                {
                    Console.WriteLine("Ошибка выбора. Назначена первая номенклатура по умолчанию.");
                    product.Description = catalog[0];
                }

                // Ввод журнала работ по изделию
                while (true)
                {
                    Console.WriteLine(string.Format("\n  Добавление работ по изделию {0}:", product.SerialNumber));
                    WorkLogEntry entry = new WorkLogEntry();

                    entry.DateTime = DateTime.Now;

                    Console.Write("  Ответственный рабочий: ");
                    entry.Responsible = Console.ReadLine();

                    Console.Write("  Затраченное время (в минутах): ");
                    int minutes;
                    if (int.TryParse(Console.ReadLine(), out minutes))
                    {
                        entry.TimeSpent = TimeSpan.FromMinutes(minutes);
                    }

                    Console.Write("  Описание работ: ");
                    entry.Description = Console.ReadLine();

                    product.WorkLogEntries.Add(entry);

                    Console.Write("  Добавить еще одну запись о работе для ЭТОГО изделия? (1 - да, 0 - нет): ");
                    if (Console.ReadLine() != "1") break;
                }

                batch.Products.Add(product);

                Console.Write("\nДобавить еще одно изделие в партию? (1 - да, 0 - нет): ");
                if (Console.ReadLine() != "1") break;
            }

            // Итоговый расчет с использованием полиморфного анализатора
            Console.WriteLine("\n=== Результаты контроля качества ===");
            Console.WriteLine(string.Format("Партия: {0} от {1:yyyy-MM-dd}", batch.Barcode, batch.ReleaseDate));
            Console.WriteLine(string.Format("Всего изделий: {0}", batch.Products.Count));

            // Здесь срабатывает полиморфизм
            int category = evaluator.Evaluate(batch);
            Console.WriteLine(string.Format("Присвоенная категория качества: {0}-я категория", category));

            Console.WriteLine("\nНажмите любую клавишу для выхода...");
            Console.ReadKey();
        }
    }
}
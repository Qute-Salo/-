using System;

namespace labP19
{
    // === METKA: PRODUCT INTERFACE ===
    public abstract class Smartphone
    {
        public string ModelName { get; protected set; }
        public string Processor { get; protected set; }
        public int RamGb { get; protected set; }
        public int StorageGb { get; protected set; }

        public abstract string GetSpecifications();
    }

    // === METKA: CONCRETE PRODUCTS ===
    public class BudgetSmartphone : Smartphone
    {
        public BudgetSmartphone()
        {
            ModelName = "Бюджетный Смартфон (Lite)";
            Processor = "MediaTek Helio G85";
            RamGb = 4;
            StorageGb = 64;
        }

        public override string GetSpecifications()
        {
            return $"[{ModelName}] Процессор: {Processor}, ОЗУ: {RamGb} ГБ, Память: {StorageGb} ГБ. Отличное бюджетное решение.";
        }
    }

    public class FlagshipSmartphone : Smartphone
    {
        public FlagshipSmartphone()
        {
            ModelName = "Флагманский Смартфон (Pro Ultra)";
            Processor = "Snapdragon 8 Gen 3";
            RamGb = 16;
            StorageGb = 512;
        }

        public override string GetSpecifications()
        {
            return $"[{ModelName}] Процессор: {Processor}, ОЗУ: {RamGb} ГБ, Память: {StorageGb} ГБ. Максимальная производительность и ИИ-функции.";
        }
    }

    // === METKA: CREATOR INTERFACE (FACTORY METHOD) ===
    public abstract class SmartphoneFactory
    {
        public abstract Smartphone CreateSmartphone();
    }

    // === METKA: CONCRETE CREATORS ===
    public class BudgetFactory : SmartphoneFactory
    {
        public override Smartphone CreateSmartphone()
        {
            return new BudgetSmartphone();
        }
    }

    public class FlagshipFactory : SmartphoneFactory
    {
        public override Smartphone CreateSmartphone()
        {
            return new FlagshipSmartphone();
        }
    }
}
using System;
using System.Windows;

namespace labP19
{
    // === METKA: UI LOGIC ===
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            LogMessage("Система управления фабрикой готова к работе. Выберите тип линии для сборки.");
        }

        private void BtnCreateBudget_Click(object sender, RoutedEventArgs e)
        {
            SmartphoneFactory factory = new BudgetFactory();
            ProduceSmartphone(factory);
        }

        private void BtnCreateFlagship_Click(object sender, RoutedEventArgs e)
        {
            SmartphoneFactory factory = new FlagshipFactory();
            ProduceSmartphone(factory);
        }

        private void ProduceSmartphone(SmartphoneFactory factory)
        {
            try
            {
                Smartphone smartphone = factory.CreateSmartphone();
                LogMessage($"[УСПЕХ] С конвейера сошло новое устройство!");
                LogMessage($"Спецификации: {smartphone.GetSpecifications()}");
                LogMessage("--------------------------------------------------------------------------------");
            }
            catch (Exception ex)
            {
                LogMessage($"[КРИТИЧЕСКАЯ ОШИБКА НА ЛИНИИ]: {ex.Message}");
            }
        }

        private void LogMessage(string message)
        {
            TxtConsoleLog.AppendText($"[{DateTime.Now:HH:mm:ss}] {message}{Environment.NewLine}");
            TxtConsoleLog.ScrollToEnd();
        }
    }
}
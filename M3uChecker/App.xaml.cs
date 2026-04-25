using System.Windows;
using M3uChecker.Services;

namespace M3uChecker;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        // 在 MainWindow 创建之前根据系统语言设置资源字典
        LocalizationManager.Instance.InitFromSystemLanguage();
        base.OnStartup(e);
    }
}


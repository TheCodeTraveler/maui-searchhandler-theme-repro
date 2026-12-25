using System.Reflection;
using Microsoft.Maui;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Internals;
using Microsoft.Maui.Controls.Xaml;
using Microsoft.Maui.Dispatching;
using Microsoft.Maui.Graphics;

Console.WriteLine($"MAUI {typeof(Shell).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0]}, .NET {Environment.Version}");

DispatcherProvider.SetCurrent(new ConsoleDispatcher());
#pragma warning disable CS0612 // MAUI 8 can't show a window without this service.
DependencyService.RegisterSingleton<ISystemResourcesProvider>(new NoSystemResources());
#pragma warning restore CS0612
var app = new App { UserAppTheme = AppTheme.Light };
var only = args.FirstOrDefault();

const string themedPage = """
	<ContentPage xmlns="http://schemas.microsoft.com/dotnet/2021/maui">
		<Shell.SearchHandler>
			<SearchHandler TextColor="{AppThemeBinding Light=Black, Dark=White}"
						   PlaceholderColor="{AppThemeBinding Light=Black, Dark=White}"
						   BackgroundColor="{AppThemeBinding Light=White, Dark=Black}" />
		</Shell.SearchHandler>
		<SearchBar TextColor="{AppThemeBinding Light=Black, Dark=White}"
				   PlaceholderColor="{AppThemeBinding Light=Black, Dark=White}"
				   BackgroundColor="{AppThemeBinding Light=White, Dark=Black}" />
	</ContentPage>
	""";

var page = new ContentPage().LoadFromXaml(themedPage);
var searchHandler = Shell.GetSearchHandler(page);
var searchBar = (SearchBar)page.Content;

ChangeThemeWhileShown(page,
	("bug", "SearchHandler.TextColor", () => searchHandler.TextColor),
	("bug", "SearchHandler.PlaceholderColor", () => searchHandler.PlaceholderColor),
	("bug", "SearchHandler.BackgroundColor", () => searchHandler.BackgroundColor),
	("control", "SearchBar.TextColor", () => searchBar.TextColor),
	("control", "SearchBar.PlaceholderColor", () => searchBar.PlaceholderColor),
	("control", "SearchBar.BackgroundColor", () => searchBar.BackgroundColor));

var workaroundPage = new WorkaroundPage();
ChangeThemeWhileShown(workaroundPage,
	("workaround", "SearchHandler.TextColor", () => workaroundPage.SearchHandler.TextColor));

void ChangeThemeWhileShown(Page shownPage, params (string Kind, string Property, Func<Color> Read)[] checks)
{
	app.Show(new Shell { Items = { new ShellContent { Content = shownPage } } });
	var lightColors = checks.Select(check => check.Read()).ToArray();
	app.UserAppTheme = AppTheme.Dark;

	foreach (var ((kind, property, read), light) in checks.Zip(lightColors))
	{
		if (only is null || only == kind)
			Console.WriteLine($"{kind}: {property} | light = {light.ToHex()} | after the change to dark = {read().ToHex()}");
	}

	app.UserAppTheme = AppTheme.Light;
}

class WorkaroundPage : ContentPage
{
	public SearchHandler SearchHandler { get; } = new();

	public WorkaroundPage()
	{
		Shell.SetSearchHandler(this, SearchHandler);
		SetSearchColors(Application.Current!.RequestedTheme);
		// The event keeps only a weak reference, so a lambda that captures locals can be collected: use a method.
		Application.Current.RequestedThemeChanged += OnRequestedThemeChanged;
	}

	void OnRequestedThemeChanged(object? sender, AppThemeChangedEventArgs e) => SetSearchColors(e.RequestedTheme);

	void SetSearchColors(AppTheme theme) => SearchHandler.TextColor = theme is AppTheme.Dark ? Colors.White : Colors.Black;
}

class App : Application
{
	Page? _page;

	public void Show(Page page)
	{
		_page = page;
		((IApplication)this).CreateWindow(null);
	}

	protected override Window CreateWindow(IActivationState? activationState) => new(_page!);
}

// Without a platform there is no dispatcher, so this one runs everything right away.
class ConsoleDispatcher : IDispatcherProvider, IDispatcher
{
	public IDispatcher GetForCurrentThread() => this;
	public bool IsDispatchRequired => false;
	public bool Dispatch(Action action) { action(); return true; }
	public bool DispatchDelayed(TimeSpan delay, Action action) => throw new NotSupportedException();
	public IDispatcherTimer CreateTimer() => throw new NotSupportedException();
}

#pragma warning disable CS0612
class NoSystemResources : ISystemResourcesProvider
{
	public IResourceDictionary GetSystemResources() => new ResourceDictionary();
}

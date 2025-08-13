using Microsoft.Playwright;

namespace TestHtmlToPdf.Services
{
	public interface IHtmlToPdfService
	{
		Task HtmlToPdfAsync(string content, Stream output, PagePdfOptions? options = null);
	}

	/// <summary>
	/// This should be registered as a singleton service in the DI container.
	/// </summary>
	internal sealed class HtmlToPdfService : IHtmlToPdfService, IAsyncDisposable
	{
		private readonly Task<IBrowser> _tBrowser;
		private readonly Task<IPlaywright> _tPlaywright;

		public HtmlToPdfService()
		{
			static async Task<(IPlaywright Playwright, IBrowser Browser)> initializePlaywrightAsync()
			{
				static async Task<(IPlaywright, IBrowser)> initializePlaywrightAsync()
				{
					var playwright = await Playwright.CreateAsync();
					var browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
					{
						Headless = true
					});

					return (playwright, browser);
				}

				try
				{
					return await initializePlaywrightAsync();
				}
				catch (PlaywrightException)
				{
					if (await Task.Run(() => Microsoft.Playwright.Program.Main(
						["install", "chromium"])) != 0)
					{
						throw new InvalidOperationException("Failed to install Playwright chromium" +
							"dependencies. Ensure that the Playwright CLI is installed and try again.");
					}

					return await initializePlaywrightAsync();
				}
			}

			var tLaunchTask = initializePlaywrightAsync();

			_tPlaywright = tLaunchTask.ContinueWith(t => t.Result.Playwright,
				TaskContinuationOptions.OnlyOnRanToCompletion);
			_tBrowser = tLaunchTask.ContinueWith(t => t.Result.Browser,
				TaskContinuationOptions.OnlyOnRanToCompletion);
		}

		public async Task HtmlToPdfAsync(string content, Stream output,
			PagePdfOptions? options = null)
		{
			var page = await (await _tBrowser).NewPageAsync();
			try
			{
				await page.SetContentAsync(content, new PageSetContentOptions
				{
					WaitUntil = WaitUntilState.Load
				});

				var pdfBytes = await page.PdfAsync(options);

				await output.WriteAsync(pdfBytes);
			}
			finally
			{
				await page.CloseAsync();
			}
		}

		public async ValueTask DisposeAsync()
		{
			if (_tBrowser.IsCompletedSuccessfully)
			{
				await (await _tBrowser).DisposeAsync();
			}

			if (_tPlaywright.IsCompletedSuccessfully)
			{
				(await _tPlaywright).Dispose();
			}
		}
	}
}

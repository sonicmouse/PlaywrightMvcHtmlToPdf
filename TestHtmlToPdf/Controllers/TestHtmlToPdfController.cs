using Microsoft.AspNetCore.Mvc;
using Microsoft.Playwright;
using TestHtmlToPdf.Services;

namespace TestHtmlToPdf.Controllers
{
	[Route("[controller]")]
	public sealed class TestHtmlToPdfController : Controller
	{
		private const double PdfPadding = 25;
		private const double PdfWidth = 8.5 * 96; // 8.5 inches at 96dpi ("Letter" size)
		private const string PdfPageFormat = "Letter";

		private readonly IViewRenderService _viewRenderService;
		private readonly IHtmlToPdfService _htmlToPdfService;

		public TestHtmlToPdfController(IViewRenderService viewRenderService,
			IHtmlToPdfService htmlToPdfService)
		{
			_viewRenderService = viewRenderService;
			_htmlToPdfService = htmlToPdfService;
		}

		public IActionResult Index()
		{
			ViewBag.Title = "HTML Preview";
			ViewBag.PdfPadding = PdfPadding;
			ViewBag.PdfWidth = PdfWidth;

			return View();
		}

		[HttpGet("pdf")]
		public async Task<IActionResult> Pdf()
		{
			ViewBag.Title = "PDF Output";
			ViewBag.PdfPadding = PdfPadding;
			ViewBag.PdfWidth = PdfWidth;
			ViewData.Model = null;

			var html = await _viewRenderService.RenderToHtmlStringAsync("TestHtmlToPdf/Index", ViewData);

			var pdfStream = new MemoryStream();
			var pd = $"{PdfPadding}px";
			await _htmlToPdfService.HtmlToPdfAsync(html, pdfStream, new PagePdfOptions
			{
				PrintBackground = true,
				Format = PdfPageFormat,
				Margin = new() { Bottom = pd, Left = pd, Right = pd, Top = pd },
			});
			pdfStream.Position = 0;

			return new FileStreamResult(pdfStream, "application/pdf");
		}
	}
}

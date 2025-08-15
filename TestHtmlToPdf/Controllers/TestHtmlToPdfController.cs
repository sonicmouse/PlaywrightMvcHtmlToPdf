using BackgroundTaskQueue.AspNetCore;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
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
		private readonly IOffloadWorkService _offloadWorkService;

		public TestHtmlToPdfController(IViewRenderService viewRenderService,
			IHtmlToPdfService htmlToPdfService, IOffloadWorkService offloadWorkService)
		{
			_viewRenderService = viewRenderService;
			_htmlToPdfService = htmlToPdfService;
			_offloadWorkService = offloadWorkService;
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

		[HttpGet("pdfOffload")]
		public IActionResult PdfOffload()
		{
			_offloadWorkService.Offload(static async (sp, _, ct) =>
			{
				var htmlToPdfService = sp.GetRequiredService<IHtmlToPdfService>();
				var viewRenderService = sp.GetRequiredService<IViewRenderService>();

				var vd = new ViewDataDictionary(new EmptyModelMetadataProvider(),
				new ModelStateDictionary())
				{
					Model = null
				};

				vd["Title"] = "HTML Preview";
				vd["PdfPadding"] = PdfPadding;
				vd["PdfWidth"] = PdfWidth;

				var html = await viewRenderService
					.RenderToHtmlStringAsync("TestHtmlToPdf/Index", vd);

				var pdfStream = new MemoryStream();
				var pd = $"{PdfPadding}px";
				await htmlToPdfService.HtmlToPdfAsync(html, pdfStream, new PagePdfOptions
				{
					PrintBackground = true,
					Format = PdfPageFormat,
					Margin = new() { Bottom = pd, Left = pd, Right = pd, Top = pd },
				});
				pdfStream.Position = 0;

				await System.IO.File.WriteAllBytesAsync("test_offload.pdf", pdfStream.ToArray());

			}, 0);

			return Accepted("Accepted");
		}
	}
}

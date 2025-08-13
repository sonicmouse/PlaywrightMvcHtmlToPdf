using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace TestHtmlToPdf.Services
{
	public interface IViewRenderService
	{
		Task<string> RenderToHtmlStringAsync<TModel>(string viewName, TModel model,
			bool includeMainLayout = true, ITempDataDictionary? tempData = null);

		Task<string> RenderToHtmlStringAsync(string viewName, ViewDataDictionary viewData,
			bool includeMainLayout = true, ITempDataDictionary? tempData = null);
	}

	/// <summary>
	/// This should be registered as a scoped service in the DI container.
	/// </summary>
	internal sealed class ViewRenderService : IViewRenderService
	{
		private readonly IRazorViewEngine _razorViewEngine;
		private readonly ITempDataProvider _tempDataProvider;
		private readonly IServiceProvider _serviceProvider;
		private readonly IHttpContextAccessor _httpContextAccessor;

		public ViewRenderService(
			IRazorViewEngine razorViewEngine,
			ITempDataProvider tempDataProvider,
			IServiceProvider serviceProvider,
			IHttpContextAccessor httpContextAccessor)
		{
			_razorViewEngine = razorViewEngine;
			_tempDataProvider = tempDataProvider;
			_serviceProvider = serviceProvider;
			_httpContextAccessor = httpContextAccessor;
		}

		public Task<string> RenderToHtmlStringAsync<TModel>(string viewName, TModel model,
			bool includeMainLayout = true, ITempDataDictionary? tempData = null)
		{
			var vd = new ViewDataDictionary<TModel>(new EmptyModelMetadataProvider(),
				new ModelStateDictionary())
			{
				Model = model
			};
			return RenderToHtmlStringAsync(viewName, vd, includeMainLayout, tempData);
		}

		public async Task<string> RenderToHtmlStringAsync(string viewName,
			ViewDataDictionary viewData, bool includeMainLayout = true,
			ITempDataDictionary? tempData = null)
		{
			ArgumentException.ThrowIfNullOrWhiteSpace(viewName);
			ArgumentNullException.ThrowIfNull(viewData);

			var httpContext = _httpContextAccessor.HttpContext ??
				new DefaultHttpContext { RequestServices = _serviceProvider };

			var descriptor = new ActionDescriptor
			{
				DisplayName = $"Render:{viewName}"
			};
			var actionContext = new ActionContext(httpContext, new RouteData(), descriptor);

			// try to get the view using GetView first (for absolute paths)
			var viewResult = _razorViewEngine.GetView(executingFilePath: null,
				viewPath: viewName, isMainPage: includeMainLayout);

			// if not found, try FindView (for view names)
			if (!viewResult.Success)
			{
				viewResult = _razorViewEngine.FindView(actionContext, viewName,
					isMainPage: includeMainLayout);
			}

			if (!viewResult.Success)
			{
				var errorMessage = string.Join(Environment.NewLine,
					[$"Unable to find view '{viewName}'. The following locations were searched:",
						..viewResult.SearchedLocations]);
				throw new InvalidOperationException(errorMessage);
			}

			await using var sw = new StringWriter();

			var viewContext = new ViewContext(actionContext, viewResult.View, viewData,
				tempData ?? new TempDataDictionary(httpContext, _tempDataProvider), sw,
					new HtmlHelperOptions());

			await viewResult.View.RenderAsync(viewContext);

			return sw.ToString();
		}
	}
}

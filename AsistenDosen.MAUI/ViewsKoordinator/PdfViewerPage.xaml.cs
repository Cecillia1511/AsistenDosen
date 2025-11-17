namespace AsistenDosen.MAUI.ViewsKoordinator;

public partial class PdfViewerPage : ContentPage
{
    public PdfViewerPage(string pdfUrl)
    {
        InitializeComponent();

        // pastikan URL valid dan bisa dimuat di WebView
        if (!string.IsNullOrWhiteSpace(pdfUrl))
        {
            // gunakan Google Docs Viewer agar bisa render PDF di iOS/Android dengan aman
            //var encodedUrl = Uri.EscapeDataString(pdfUrl);
            //var viewerUrl = $"https://docs.google.com/gview?embedded=true&url={encodedUrl}";
            //WebViewSource wvs = pdfUrl;

            WebView wv = new WebView();
            wv.Source = pdfUrl;

            PdfWebView.Source = wv.Source;
        }
        else
        {
            DisplayAlert("Error", "URL file PDF tidak valid.", "OK");
        }
    }
}

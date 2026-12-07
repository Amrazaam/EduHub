// Generate the downloadable certificate document.
using iTextSharp.text;
using iTextSharp.text.pdf;
namespace EduHub.Web;
// Define the certificate pdf type.
public static class CertificatePdf
{
    // Use a Unicode font installed on the host. Right-to-left shaping is done by iTextSharp.
    public static byte[] Make(string student, string course, string code, DateTime issued, IConfiguration config)
    {
        // Prepare the font path value.
        var fontPath = config["Certificate:FontPath"];
        // Check this condition before running the next operation.
        if (string.IsNullOrWhiteSpace(fontPath))
        fontPath = OperatingSystem.IsWindows()
        ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), "arial.ttf")
        : "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf";
        // Check this condition before running the next operation.
        if (!File.Exists(fontPath))
        // Report the error to the caller.
        throw new EduHub.Services.AppError("Certificate font is not installed. Configure Certificate:FontPath.", 503);
        using var output = new MemoryStream();
        using var doc = new Document(PageSize.A4.Rotate(), 48, 48, 48, 48);
        // Prepare the writer value.
        var writer = PdfWriter.GetInstance(doc, output);
        // Set close stream.
        writer.CloseStream = false;
        // Prepare the font value.
        var font = BaseFont.CreateFont(fontPath, BaseFont.IDENTITY_H, BaseFont.EMBEDDED);
        doc.Open();
        // Prepare the border value.
        var border = writer.DirectContent;
        border.SetColorStroke(new BaseColor(92, 62, 215));
        border.SetLineWidth(3);
        border.Rectangle(24, 24, doc.PageSize.Width - 48, doc.PageSize.Height - 48);
        border.Stroke();
        // Create table for this operation.
        var table = new PdfPTable(1)
        {
            WidthPercentage = 100
        };
        void Line(string text, float size, int padding, bool rtl = false)
        {
            table.AddCell(new PdfPCell(new Phrase(text, new Font(font, size)))
            {
                Border = Rectangle.NO_BORDER,
                HorizontalAlignment = Element.ALIGN_CENTER,
                RunDirection = rtl ? PdfWriter.RUN_DIRECTION_RTL : PdfWriter.RUN_DIRECTION_LTR,
                PaddingTop = padding,
                PaddingBottom = padding
            });
        }
        // Handle arabic.
        static bool Arabic(string s) => s.Any(c => c >= '\u0600' && c <= '\u08ff');
        Line("EduHub", 25, 8);
        Line("شهادة إتمام الدورة", 32, 10, true);
        Line("تُمنح هذه الشهادة إلى", 15, 8, true);
        Line(student, 26, 10, Arabic(student));
        Line("لإتمام الدورة التعليمية", 15, 8, true);
        Line(course, 22, 10, Arabic(course));
        Line($"Issued: {issued:yyyy-MM-dd}", 12, 8);
        Line($"Verification: {code}", 10, 5);
        doc.Add(table);
        doc.Close();
        // Return the result to the caller.
        return output.ToArray();
    }
}

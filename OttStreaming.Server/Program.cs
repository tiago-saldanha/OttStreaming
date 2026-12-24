using Microsoft.AspNetCore.StaticFiles;
using OttStreaming.Server.Middlewares;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

var contentTypeProvider = new FileExtensionContentTypeProvider();

contentTypeProvider.Mappings[".m3u8"] = "application/vnd.apple.mpegurl";
contentTypeProvider.Mappings[".ts"] = "video/mp2t";
contentTypeProvider.Mappings[".m4s"] = "video/iso.segment";
contentTypeProvider.Mappings[".mp4"] = "video/mp4";

app.UseMiddleware<StreamingLoggingMiddleware>();

app.UseStaticFiles(
    new StaticFileOptions
    {
        ContentTypeProvider = contentTypeProvider
    }
);

app.MapGet("/", () => "OTT Streaming Server is running!");

app.Run();

// Background Worker host (Figure 2). Jobs such as code rotation are added in later steps.
var builder = Host.CreateApplicationBuilder(args);

var host = builder.Build();
host.Run();

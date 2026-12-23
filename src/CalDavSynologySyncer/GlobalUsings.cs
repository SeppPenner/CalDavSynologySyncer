#pragma warning disable IDE0065 // Die using-Anweisung wurde falsch platziert.
global using System.Diagnostics;
global using System.Diagnostics.CodeAnalysis;
global using System.Reflection;

global using CalDAVNet;
global using CalDAVNet.Extensions;

global using CalDavSynologySyncer.Configuration;
global using CalDavSynologySyncer.Constants;
global using CalDavSynologySyncer.Exceptions;
global using CalDavSynologySyncer.Extensions;
global using CalDavSynologySyncer.Helpers;

global using Ical.Net;
global using Ical.Net.CalendarComponents;
global using Ical.Net.DataTypes;

global using Serilog;
global using Serilog.Core;
global using Serilog.Events;
global using Serilog.Exceptions;

global using DateTimeZoneProviders = NodaTime.DateTimeZoneProviders;
global using ILogger = Serilog.ILogger;
global using LocalDateTime = NodaTime.LocalDateTime;
#pragma warning restore IDE0065 // Die using-Anweisung wurde falsch platziert.
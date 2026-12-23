namespace Armada.Core
{
    using SyslogLogging;

    /// <summary>
    /// Logging modules that send nothing to a syslog server. The parameterless <see cref="LoggingModule"/> connects a
    /// UDP socket to 127.0.0.1:514 that stays open until the module is collected; a module made here opens no socket,
    /// so code that makes one per call or per object (and the tests, which make thousands) cannot use up the sockets
    /// of the machine.
    /// </summary>
    public static class LocalLogging
    {
        // Never written: file logging stays disabled. The file constructor is the only one that takes no syslog server.
        private const string _UnusedFile = "armada-unused.log";

        /// <summary>
        /// A logging module that writes to the console only, or nowhere.
        /// </summary>
        /// <param name="enableConsole">True to write to the console, as the parameterless module does.</param>
        /// <returns>The module.</returns>
        public static LoggingModule Create(bool enableConsole = false)
        {
            LoggingModule logging = new LoggingModule(_UnusedFile, FileLoggingMode.Disabled, enableConsole);
            return logging;
        }
    }
}

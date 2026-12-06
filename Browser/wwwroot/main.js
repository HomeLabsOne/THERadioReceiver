try {
    const { dotnet } = await import('./_framework/dotnet.js');
    const dotnetRuntime = await dotnet
        .withDiagnosticTracing(false)
        .withApplicationArgumentsFromQuery()
        .create();

    const config = dotnetRuntime.getConfig();
    await dotnetRuntime.runMain(config.mainAssemblyName, [globalThis.location.href]);
} catch (error) {
    console.error('Failed to start THERadioReceiver:', error);
    const container = document.getElementById('out');
    container.className = 'startup-error';
    container.setAttribute('role', 'alert');
    container.textContent = 'THERadioReceiver could not start. See the browser console for details.';
}

// The other half of BrowserPage.cs
mergeInto(LibraryManager.library, {
    PageHasCursor: function () {
        return Module.canvas.matches(":hover") ? 1 : 0;
    },

    PageIsFullScreen: function () {
        return document.fullscreenElement ? 1 : 0;
    },

    // Unity itself would wait for the next click.
    PageSetFullScreen: function (isOn) {
        var change = null;
        if (isOn)
            change = Module.canvas.requestFullscreen();
        else if (document.fullscreenElement)
            change = document.exitFullscreen();

        // The browser may refuse it, and then we just stay on the page.
        if (change)
            change.catch(function () {});
    },

    PageOpen: function (url) {
        window.open(UTF8ToString(url), "_blank");
    },
});

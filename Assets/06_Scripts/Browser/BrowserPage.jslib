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
            // The whole page, so the crown is there as well.
            change = document.documentElement.requestFullscreen();
        else if (document.fullscreenElement)
            change = document.exitFullscreen();

        // The browser may refuse it, and then we just stay on the page.
        if (change)
            change.catch(function () {});
    },

    PageOpen: function (url) {
        window.open(UTF8ToString(url), "_blank");
    },

    // It is in the template of the page.
    PageShowCrown: function (x, y, size) {
        var crown = document.getElementById("crown");
        if (!crown)
            return 0;

        var game = Module.canvas.getBoundingClientRect();
        crown.style.left = game.left + x * game.width + "px";
        crown.style.top = game.top + y * game.height + "px";
        crown.style.height = size * game.height + "px";
        crown.classList.add("shown");
        return 1;
    },

    PageHideCrown: function () {
        var crown = document.getElementById("crown");
        if (crown)
            crown.classList.remove("shown");
    },
});

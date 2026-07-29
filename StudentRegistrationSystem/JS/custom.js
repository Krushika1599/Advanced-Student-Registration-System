/* =========================================================
   Student Registration System - Custom JS
   HARDENED VERSION: every initializer below runs inside its
   own try/catch. Previously, if ANY one of these threw during
   $(document).ready (e.g. intl-tel-input failing to init, or
   locations.json not being reachable), the rest of the queued
   callbacks never ran - which is exactly what makes buttons on
   the page look "completely dead" with no console output shown
   to the user. Now a single failure is logged and isolated, and
   the ASP.NET postback buttons (Verify Email, Submit, etc.) are
   unaffected because they never depended on this file to begin
   with - only the pure client-side widgets (phone flag, cascading
   dropdowns, photo preview, dark mode) do.
   ========================================================= */

var locationData = {};
var iti = null;              // intl-tel-input instance
var isSyncingCountry = false; // guards against infinite ddlCountry <-> flag loops

// Remembers the user's last picks so they can be restored after an
// UpdatePanel async postback (e.g. clicking Verify Email) re-renders
// ddlCountry/ddlState/ddlDistrict back down to just their placeholder
// option, and re-creates #txtMobile blank (neither is server-tracked,
// since their real content was only ever added by this script).
var lastCountryVal = "";
var lastStateVal = "";
var lastDistrictVal = "";
var lastMobileNationalNumber = "";
var lastMobileCountryIso2 = null;

// True only while the phone widget is applying its automatic IP-based
// country guess (initialCountry: "auto"). That guess fires the exact same
// "countrychange" event as a real user click on the flag - without this
// guard, every fresh page load (including the reload after a full-postback
// Submit) re-ran the auto-detect and cascaded into resetting Country/State/
// District and clearing the typed mobile number, even though the user
// never touched the phone widget.
var isAutoDetectingCountry = false;

// Country/State/District/Mobile only ever exist client-side, so unlike the
// real server controls (Name, Email, Gender, DOB, Address, Course, Semester -
// which ASP.NET restores automatically via ViewState) they have nothing to
// repopulate from after a FULL page postback (e.g. Submit re-displaying the
// page because of a validation error - fixed to a real PostBackTrigger, so
// it's a genuine navigation, not an UpdatePanel refresh). The async
// rehydration above already handles UpdatePanel postbacks; this covers the
// full-postback case using sessionStorage, since plain JS variables don't
// survive a real page navigation the way they survive an async refresh.
var SESSION_KEY = "studentRegFormState";

function saveFormStateToSession() {
    try {
        sessionStorage.setItem(SESSION_KEY, JSON.stringify({
            country: lastCountryVal,
            state: lastStateVal,
            district: lastDistrictVal,
            mobileNumber: lastMobileNationalNumber,
            mobileIso2: lastMobileCountryIso2
        }));
    } catch (err) {
        // sessionStorage unavailable (private browsing, etc.) - degrade silently,
        // same as everything else in this file.
    }
}

function restoreLocationAfterFullPostback() {
    if (document.body.getAttribute("data-postback") !== "true") return false;
    if ($.isEmptyObject(locationData)) return false;

    var saved = readSavedFormState();
    if (!saved || !saved.country) return false;

    lastCountryVal = saved.country;
    lastStateVal = saved.state || "";
    lastDistrictVal = saved.district || "";

    $(SEL_COUNTRY).val(lastCountryVal);
    populateStates(SEL_COUNTRY, SEL_STATE, SEL_DISTRICT);
    if (lastStateVal) {
        $(SEL_STATE).val(lastStateVal);
        populateDistricts(SEL_COUNTRY, SEL_STATE, SEL_DISTRICT);
        if (lastDistrictVal) $(SEL_DISTRICT).val(lastDistrictVal);
    }
    toggleOtherInput(SEL_STATE, SEL_STATE_OTHER);
    toggleOtherInput(SEL_DISTRICT, SEL_DISTRICT_OTHER);

    // Setting .val() above does NOT fire the "change" handlers in
    // bindCascadingDropdowns(), so the hidden server mirrors (which Submit
    // actually reads) would otherwise stay empty after this restore. Sync
    // them explicitly here.
    $(SEL_COUNTRY_SERVER_MIRROR).val(lastCountryVal);
    $(SEL_STATE_SERVER_MIRROR).val(lastStateVal);
    $(SEL_DISTRICT_SERVER_MIRROR).val(lastDistrictVal);
    return true;
}

/* ---------------------------------------------------------
   EDIT MODE: when Default.aspx is opened as ?editId=N, the
   server (LoadStudentForEdit) pre-fills the hidden mirror
   TextBoxes (txtCountryServer/txtStateServer/txtDistrictServer)
   with the student's saved Country/State/District directly via
   ViewState/render - unlike restoreLocationAfterFullPostback(),
   this runs on a plain GET (data-postback="false"), so it reads
   straight from the mirrors instead of sessionStorage.
--------------------------------------------------------- */
function restoreLocationFromServerMirror() {
    var country = $(SEL_COUNTRY_SERVER_MIRROR).val();
    if (!country || $.isEmptyObject(locationData)) return false;

    var state = $(SEL_STATE_SERVER_MIRROR).val() || "";
    var district = $(SEL_DISTRICT_SERVER_MIRROR).val() || "";

    lastCountryVal = country;
    $(SEL_COUNTRY).val(country);
    populateStates(SEL_COUNTRY, SEL_STATE, SEL_DISTRICT);

    if (state) {
        $(SEL_STATE).val(state);
        // If `state` isn't one of the known options for this country (e.g. it
        // was originally typed into the "Other" box), the assignment above is
        // silently ignored by the browser - fall back to selecting "Other" and
        // pre-filling the free-text box with the real value instead of losing it.
        if ($(SEL_STATE).val() !== state) {
            $(SEL_STATE).val("Other");
            $(SEL_STATE_OTHER).val(state);
        }
        lastStateVal = $(SEL_STATE).val();
        populateDistricts(SEL_COUNTRY, SEL_STATE, SEL_DISTRICT);

        if (district) {
            $(SEL_DISTRICT).val(district);
            if ($(SEL_DISTRICT).val() !== district) {
                $(SEL_DISTRICT).val("Other");
                $(SEL_DISTRICT_OTHER).val(district);
            }
            lastDistrictVal = $(SEL_DISTRICT).val();
        }
    }

    toggleOtherInput(SEL_STATE, SEL_STATE_OTHER);
    toggleOtherInput(SEL_DISTRICT, SEL_DISTRICT_OTHER);

    // Keep the mirrors as the real saved text (not the literal "Other"), which
    // is what btnSubmit_Click expects if the user never touches these fields.
    $(SEL_COUNTRY_SERVER_MIRROR).val(country);
    $(SEL_STATE_SERVER_MIRROR).val(state);
    $(SEL_DISTRICT_SERVER_MIRROR).val(district);

    saveFormStateToSession();
    return true;
}

function restoreMobileAfterFullPostback() {
    if (document.body.getAttribute("data-postback") !== "true") return false;

    var saved = readSavedFormState();
    if (!saved || !saved.mobileNumber) return false;

    lastMobileNationalNumber = saved.mobileNumber;
    lastMobileCountryIso2 = saved.mobileIso2 || null;

    var input = document.querySelector("#txtMobile");
    if (input) {
        input.value = lastMobileNationalNumber;
        if (iti && lastMobileCountryIso2) iti.setCountry(lastMobileCountryIso2);
        updateMobileValidationState();
    }
    return true;
}

/* ---------------------------------------------------------
   EDIT MODE: txtMobileServer is pre-filled server-side by
   LoadStudentForEdit() with the student's saved "+91 XXXXXXXXXX"
   value. On a plain GET (?editId=N) there is nothing in
   sessionStorage yet, so restoreMobileAfterFullPostback() above
   won't fire - this reads the number straight from that mirror
   instead and hands it to intl-tel-input.
--------------------------------------------------------- */
function restoreMobileFromServerMirror() {
    var full = ($(SEL_MOBILE_SERVER_MIRROR).val() || "").trim();
    if (!full) return false;

    var input = document.querySelector("#txtMobile");
    if (!input || !iti) return false;

    lastMobileNationalNumber = full;
    try {
        iti.setNumber(full.replace(/\s+/g, ""));
    } catch (err) {
        // Fall back to just dropping the raw text in if intl-tel-input can't parse it.
        input.value = full;
    }
    updateMobileValidationState();
    return true;
}

function readSavedFormState() {
    try {
        var raw = sessionStorage.getItem(SESSION_KEY);
        return raw ? JSON.parse(raw) : null;
    } catch (err) {
        return null;
    }
}

// Selectors use "ends with" ($=) instead of a hard-coded "#ddlCountry" id
// because ASP.NET can render the id as either "ddlCountry" (ClientIDMode=AutoID,
// no naming container) or something like "ctl00_MainContent_ddlCountry"
// (if it ever sits inside a naming container).
var SEL_COUNTRY = "select[id$='ddlCountry']";
var SEL_STATE = "select[id$='ddlState']";
var SEL_DISTRICT = "select[id$='ddlDistrict']";

// "Other" free-text fallback inputs for State / District.
var SEL_STATE_OTHER = "input[id$='txtStateOther']";
var SEL_DISTRICT_OTHER = "input[id$='txtDistrictOther']";

// Hidden mirror TextBox that the RequiredFieldValidator (rfvMobile) validates.
var SEL_MOBILE_SERVER_MIRROR = "input[id$='txtMobileServer']";

// Hidden mirror TextBoxes for Country/State/District. ddlCountry/ddlState/ddlDistrict's
// option lists only ever exist client-side (built from locations.json below), so their
// server-side SelectedValue can never be trusted on postback - these mirrors are what
// validation and Submit actually read, and are kept in sync with the dropdowns here.
var SEL_COUNTRY_SERVER_MIRROR = "input[id$='txtCountryServer']";
var SEL_STATE_SERVER_MIRROR = "input[id$='txtStateServer']";
var SEL_DISTRICT_SERVER_MIRROR = "input[id$='txtDistrictServer']";

// Manual overrides for any entry in locations.json whose display text does
// NOT match the official country name used by intl-tel-input's country data.
var COUNTRY_NAME_TO_ISO2_OVERRIDES = {
    "usa": "us",
    "uk": "gb"
};

/* ---------------------------------------------------------
   Small helper: run fn now, but never let it take the rest
   of the boot sequence down with it.
--------------------------------------------------------- */
function safeRun(label, fn) {
    try {
        fn();
    } catch (err) {
        console.error("[custom.js] '" + label + "' failed - continuing without it.", err);
    }
}

$(document).ready(function () {
    safeRun("initIntlTelInput", initIntlTelInput);
    safeRun("restoreMobileAfterFullPostback", function () {
        var restoredFromSession = restoreMobileAfterFullPostback();
        if (!restoredFromSession) safeRun("restoreMobileFromServerMirror", restoreMobileFromServerMirror);
    });
    safeRun("loadLocationData", loadLocationData);
    safeRun("bindCascadingDropdowns", bindCascadingDropdowns);
    safeRun("bindOtherFieldToggles", bindOtherFieldToggles);
    safeRun("bindEmailChangeReset", bindEmailChangeReset);
    safeRun("bindPhotoPreview", bindPhotoPreview);
    safeRun("bindCharacterCounter", bindCharacterCounter);
    safeRun("bindGridSearchHighlight", bindGridSearchHighlight);
    safeRun("wireAsyncPostbackRehydration", wireAsyncPostbackRehydration);

    // Diagnostic: confirms this file finished loading and running.
    // Open the browser console (F12) and reload the page - you should
    // see this line. If you do NOT see it, custom.js itself never
    // executed (404 on JS/custom.js, or a CDN script above it in the
    // <head>/<body> threw before the browser even got here) - that
    // points at a script LOADING problem, not a logic problem.
    console.log("[custom.js] boot sequence complete.");
});

/* ---------------------------------------------------------
   Restore Country/State/District selection + typed mobile
   number after any UpdatePanel async postback (Verify Email,
   Verify OTP, Resend OTP, a failed Submit, etc.). These fields
   are populated purely client-side, so the server's own re-render
   of the panel always resets them to empty - this puts the
   user's previous entries right back afterward.
--------------------------------------------------------- */
function wireAsyncPostbackRehydration() {
    if (!(window.Sys && Sys.WebForms && Sys.WebForms.PageRequestManager)) {
        console.warn("[custom.js] PageRequestManager not available - Country/State/District " +
            "and the mobile number widget will not survive an async postback (e.g. after Verify Email).");
        return;
    }

    Sys.WebForms.PageRequestManager.getInstance().add_endRequest(function (sender, args) {
        if (args.get_error()) return; // an error already surfaces elsewhere; nothing to rehydrate
        safeRun("rehydrateAfterAsyncPostback", rehydrateAfterAsyncPostback);
    });
}

function rehydrateAfterAsyncPostback() {
    // Re-populate Country from the ALREADY-loaded locationData (no need to
    // re-fetch JSON) and restore whatever the user had selected before.
    var $country = $(SEL_COUNTRY);
    if ($country.length && !$.isEmptyObject(locationData)) {
        $country.empty().append('<option value="">-- Select Country --</option>');
        $.each(locationData, function (country) {
            $country.append('<option value="' + country + '">' + country + '</option>');
        });

        if (lastCountryVal) {
            $country.val(lastCountryVal);
            populateStates(SEL_COUNTRY, SEL_STATE, SEL_DISTRICT);
            if (lastStateVal) {
                $(SEL_STATE).val(lastStateVal);
                populateDistricts(SEL_COUNTRY, SEL_STATE, SEL_DISTRICT);
                if (lastDistrictVal) $(SEL_DISTRICT).val(lastDistrictVal);
            }

            // Same reasoning as restoreLocationAfterFullPostback(): .val() doesn't
            // fire "change", so the hidden server mirrors need to be set explicitly
            // or Submit will think nothing was selected after this UpdatePanel refresh.
            $(SEL_COUNTRY_SERVER_MIRROR).val(lastCountryVal);
            $(SEL_STATE_SERVER_MIRROR).val(lastStateVal);
            $(SEL_DISTRICT_SERVER_MIRROR).val(lastDistrictVal);
        }
        toggleOtherInput(SEL_STATE, SEL_STATE_OTHER);
        toggleOtherInput(SEL_DISTRICT, SEL_DISTRICT_OTHER);
    }

    // The plain #txtMobile input is re-created blank on every panel refresh,
    // so intl-tel-input needs to be re-attached and any previously typed
    // number/country restored.
    safeRun("initIntlTelInput (rehydrate)", function () {
        initIntlTelInput();
        var input = document.querySelector("#txtMobile");
        if (input && lastMobileNationalNumber) {
            input.value = lastMobileNationalNumber;
            if (iti && lastMobileCountryIso2) iti.setCountry(lastMobileCountryIso2);
            updateMobileValidationState();
        }
    });
}

/* ---------------------------------------------------------
   Load Country/State/District JSON (local file, no API)
--------------------------------------------------------- */
function loadLocationData() {
    $.getJSON("JS/locations.json", function (data) {
        locationData = data;

        var $country = $(SEL_COUNTRY);
        var currentCountry = $country.val(); // preserve selection across a postback, if any

        $country.empty().append('<option value="">-- Select Country --</option>');
        $.each(data, function (country) {
            $country.append('<option value="' + country + '">' + country + '</option>');
        });

        if (currentCountry) {
            $country.val(currentCountry);
            populateStates(SEL_COUNTRY, SEL_STATE, SEL_DISTRICT);
        } else {
            var restoredFromSession = false;
            safeRun("restoreLocationAfterFullPostback", function () {
                restoredFromSession = restoreLocationAfterFullPostback();
            });
            if (!restoredFromSession) {
                safeRun("restoreLocationFromServerMirror", restoreLocationFromServerMirror);
            }
        }

        syncPhoneFromCountryDropdown(false);
    }).fail(function (jqxhr, status, err) {
        // This used to fail silently. If your locations.json is actually at
        // the site ROOT (as uploaded) rather than under a "JS/" folder, this
        // 404s every time and Country/State/District cascading never works -
        // but that alone would NOT stop the Verify Email / Submit buttons.
        console.warn("Could not load locations.json (" + status + "). " +
            "Check that the file exists at JS/locations.json relative to this page.", err);
    });
}

/* ---------------------------------------------------------
   Cascading dropdown wiring (Country -> State -> District)
--------------------------------------------------------- */
function bindCascadingDropdowns() {
    $(document).on("change", SEL_COUNTRY, function () {
        lastCountryVal = $(this).val();
        lastStateVal = "";
        lastDistrictVal = "";
        $(SEL_COUNTRY_SERVER_MIRROR).val(lastCountryVal);
        $(SEL_STATE_SERVER_MIRROR).val("");
        $(SEL_DISTRICT_SERVER_MIRROR).val("");
        populateStates(SEL_COUNTRY, SEL_STATE, SEL_DISTRICT);
        syncPhoneFromCountryDropdown(true);
        toggleOtherInput(SEL_STATE, SEL_STATE_OTHER);
        toggleOtherInput(SEL_DISTRICT, SEL_DISTRICT_OTHER);
        saveFormStateToSession();
    });

    $(document).on("change", SEL_STATE, function () {
        lastStateVal = $(this).val();
        lastDistrictVal = "";
        $(SEL_STATE_SERVER_MIRROR).val(lastStateVal);
        $(SEL_DISTRICT_SERVER_MIRROR).val("");
        populateDistricts(SEL_COUNTRY, SEL_STATE, SEL_DISTRICT);
        toggleOtherInput(SEL_STATE, SEL_STATE_OTHER);
        toggleOtherInput(SEL_DISTRICT, SEL_DISTRICT_OTHER);
        saveFormStateToSession();
    });

    $(document).on("change", SEL_DISTRICT, function () {
        lastDistrictVal = $(this).val();
        $(SEL_DISTRICT_SERVER_MIRROR).val(lastDistrictVal);
        toggleOtherInput(SEL_DISTRICT, SEL_DISTRICT_OTHER);
        saveFormStateToSession();
    });
}

function populateStates(countryDdlSelector, stateDdlSelector, districtDdlSelector) {
    var country = $(countryDdlSelector).val();
    var $state = $(stateDdlSelector);
    var $district = $(districtDdlSelector);

    $state.empty().append('<option value="">-- Select State --</option>');
    $district.empty().append('<option value="">-- Select District --</option>');

    if (country && locationData[country]) {
        $.each(locationData[country], function (state) {
            $state.append('<option value="' + state + '">' + state + '</option>');
        });
    }
    $state.append('<option value="Other">Other</option>');
}

function populateDistricts(countryDdlSelector, stateDdlSelector, districtDdlSelector) {
    var country = $(countryDdlSelector).val();
    var state = $(stateDdlSelector).val();
    var $district = $(districtDdlSelector);

    $district.empty().append('<option value="">-- Select District --</option>');

    if (country && state && state !== "Other" && locationData[country] && locationData[country][state]) {
        $.each(locationData[country][state], function (i, district) {
            $district.append('<option value="' + district + '">' + district + '</option>');
        });
    }
    $district.append('<option value="Other">Other</option>');
}

/* ---------------------------------------------------------
   State / District "Other" free-text fallback
--------------------------------------------------------- */
function bindOtherFieldToggles() {
    toggleOtherInput(SEL_STATE, SEL_STATE_OTHER);
    toggleOtherInput(SEL_DISTRICT, SEL_DISTRICT_OTHER);
}

function toggleOtherInput(ddlSelector, otherInputSelector) {
    var isOther = $(ddlSelector).val() === "Other";
    var $other = $(otherInputSelector);

    if (isOther) {
        $other.show();
    } else {
        $other.hide().val("");
    }
}

/* ---------------------------------------------------------
   intl-tel-input setup for mobile number
--------------------------------------------------------- */
function initIntlTelInput() {
    var input = document.querySelector("#txtMobile");
    if (!input) {
        console.warn("[custom.js] #txtMobile not found - skipping phone widget init.");
        return;
    }
    if (typeof window.intlTelInput === "undefined") {
        console.warn("[custom.js] intl-tel-input library not loaded (CDN blocked?) - skipping phone widget init.");
        return;
    }

    iti = window.intlTelInput(input, {
        initialCountry: "auto",
        separateDialCode: true, // shows "+91" etc. as a fixed prefix next to the flag,
        // and it updates automatically whenever the country
        // changes (via flag click OR via syncPhoneFromCountryDropdown)
        dropdownContainer: document.body,
        geoIpLookup: function (callback) {
            $.get("https://ipapi.co/json", function () { })
                .always(function (resp) {
                    var countryCode = (resp && resp.country_code) ? resp.country_code : "in";
                    isAutoDetectingCountry = true; // the setCountry() this triggers is NOT a user action
                    callback(countryCode);
                })
                .fail(function () {
                    isAutoDetectingCountry = true;
                    callback("in"); // never leave the callback unfired if the geoIP call errors
                });
        },
        utilsScript: "https://cdnjs.cloudflare.com/ajax/libs/intl-tel-input/17.0.19/js/utils.js"
    });

    input.addEventListener("input", updateMobileValidationState);
    input.addEventListener("blur", updateMobileValidationState);

    input.addEventListener("countrychange", function () {
        if (isSyncingCountry) return;
        if (isAutoDetectingCountry) {
            // This firing came from the automatic IP-based guess on page load,
            // not the user clicking the flag - don't cascade into resetting
            // Country/State/District or clearing the mobile number for it.
            isAutoDetectingCountry = false;
            return;
        }
        safeRun("syncCountryDropdownFromPhone", syncCountryDropdownFromPhone);
        safeRun("updateMobileValidationState", updateMobileValidationState);
    });
}

/* ---------------------------------------------------------
   Country dropdown <-> phone flag bidirectional sync
--------------------------------------------------------- */
function syncPhoneFromCountryDropdown(clearExistingNumber) {
    if (!iti) return;
    var country = $(SEL_COUNTRY).val();
    var iso2 = countryNameToIso2(country);
    if (!iso2) return;

    isSyncingCountry = true;
    iti.setCountry(iso2);
    if (clearExistingNumber) {
        var input = document.querySelector("#txtMobile");
        if (input) input.value = "";
        updateMobileValidationState();
    }
    isSyncingCountry = false;
}

function syncCountryDropdownFromPhone() {
    if (!iti) return;
    var data = iti.getSelectedCountryData();
    if (!data || !data.iso2) return;

    var ddlValue = ddlCountryValueForIso2(data.iso2);
    if (ddlValue) {
        isSyncingCountry = true;
        $(SEL_COUNTRY).val(ddlValue).trigger("change");
        isSyncingCountry = false;
    }
}

function countryNameToIso2(name) {
    if (!name || !iti || typeof window.intlTelInputGlobals === "undefined") return null;
    var key = name.toLowerCase();

    if (COUNTRY_NAME_TO_ISO2_OVERRIDES[key]) return COUNTRY_NAME_TO_ISO2_OVERRIDES[key];

    var all = window.intlTelInputGlobals.getCountryData();
    for (var i = 0; i < all.length; i++) {
        if (all[i].name.toLowerCase() === key) return all[i].iso2;
    }
    for (var j = 0; j < all.length; j++) {
        if (all[j].name.toLowerCase().indexOf(key) === 0) return all[j].iso2;
    }
    return null;
}

function ddlCountryValueForIso2(iso2) {
    var match = null;
    $(SEL_COUNTRY + " option").each(function () {
        var val = $(this).val();
        if (!val) return;
        if (countryNameToIso2(val) === iso2) {
            match = val;
            return false;
        }
    });
    return match;
}

/* ---------------------------------------------------------
   Mobile number validation + hidden field sync
--------------------------------------------------------- */
function updateMobileValidationState() {
    var hidden = document.querySelector("#hdnFullMobile");
    var serverMirror = document.querySelector(SEL_MOBILE_SERVER_MIRROR);
    if (!iti || !hidden) return;

    var input = document.querySelector("#txtMobile");
    var hasValue = input && input.value.trim().length > 0;

    if (hasValue && iti.isValidNumber()) {
        var full = formatFullMobile();
        hidden.value = full;
        if (serverMirror) serverMirror.value = full;
        $("#mobileValidIcon").show();
        $("#mobileInvalidMsg").hide();
    } else {
        hidden.value = "";
        if (serverMirror) serverMirror.value = "";
        $("#mobileValidIcon").hide();
        if (hasValue) {
            $("#mobileInvalidMsg").show();
        } else {
            $("#mobileInvalidMsg").hide();
        }
    }

    // Keep a copy of what's currently typed so it can be restored if an
    // UpdatePanel refresh re-creates #txtMobile blank.
    lastMobileNationalNumber = input ? input.value : "";
    lastMobileCountryIso2 = iti.getSelectedCountryData() ? iti.getSelectedCountryData().iso2 : null;
    saveFormStateToSession();
}

/* ---------------------------------------------------------
   If the user edits the email after it was verified, the old
   verification no longer applies.
--------------------------------------------------------- */
function bindEmailChangeReset() {
    $(document).on("input", "input[id$='txtEmail']", function () {
        var verifiedFlag = document.querySelector("input[id$='hdnEmailVerified']");
        if (verifiedFlag) verifiedFlag.value = "false";
    });
}

function formatFullMobile() {
    var e164 = iti.getNumber();
    var dialCode = iti.getSelectedCountryData().dialCode;
    var prefix = "+" + dialCode;
    var rest = e164.indexOf(prefix) === 0 ? e164.substring(prefix.length) : e164.replace("+", "");
    return prefix + " " + rest.trim();
}

/* ---------------------------------------------------------
   Photo Upload: preview + client side validation (2MB, jpg/jpeg/png)
--------------------------------------------------------- */
function bindPhotoPreview() {
    $(document).on("change", "#fuPhoto", function () {
        var file = this.files[0];
        if (!file) return;

        var allowed = ["image/jpeg", "image/jpg", "image/png"];
        var maxSizeBytes = 2 * 1024 * 1024;

        if (allowed.indexOf(file.type) === -1) {
            showToast("Only JPG, JPEG, PNG images are allowed.", "danger");
            $(this).val("");
            return;
        }
        if (file.size > maxSizeBytes) {
            showToast("Image size must not exceed 2MB.", "danger");
            $(this).val("");
            return;
        }

        var reader = new FileReader();
        reader.onload = function (e) {
            $("#imgPreview").attr("src", e.target.result).show();
        };
        reader.readAsDataURL(file);
    });
}

/* ---------------------------------------------------------
   Live character counter (e.g. for Address textarea)
--------------------------------------------------------- */
function bindCharacterCounter() {
    $(document).on("input", "#txtAddress", function () {
        var max = 400;
        var len = $(this).val().length;
        $("#addressCharCount").text(len + " / " + max);
    });
}

/* ---------------------------------------------------------
   OTP resend cooldown timer
--------------------------------------------------------- */
function startResendTimer(seconds) {
    var $btn = $("#btnResendOtp");
    $btn.prop("disabled", true);
    var remaining = seconds;
    $btn.text("Resend OTP (" + remaining + "s)");

    var timer = setInterval(function () {
        remaining--;
        if (remaining <= 0) {
            clearInterval(timer);
            $btn.prop("disabled", false).text("Resend OTP");
        } else {
            $btn.text("Resend OTP (" + remaining + "s)");
        }
    }, 1000);
}

/* ---------------------------------------------------------
   Toast Notifications (Bootstrap 5 toast, built dynamically)
--------------------------------------------------------- */
function showToast(message, type) {
    type = type || "primary";
    if (typeof bootstrap === "undefined") {
        // Bootstrap JS didn't load - fall back to a plain alert so the
        // user still gets feedback instead of silence.
        alert(message);
        return;
    }
    var toastId = "toast_" + new Date().getTime();
    var html =
        '<div id="' + toastId + '" class="toast align-items-center text-white bg-' + type + ' border-0" role="alert" aria-live="assertive" aria-atomic="true">' +
        '  <div class="d-flex">' +
        '    <div class="toast-body">' + message + '</div>' +
        '    <button type="button" class="btn-close btn-close-white me-2 m-auto" data-bs-dismiss="toast"></button>' +
        '  </div>' +
        '</div>';

    if ($("#toastContainer").length === 0) {
        $("body").append('<div id="toastContainer" class="toast-container position-fixed bottom-0 end-0 p-3" style="z-index:2000"></div>');
    }
    $("#toastContainer").append(html);
    var toastEl = document.getElementById(toastId);
    var toast = new bootstrap.Toast(toastEl, { delay: 4000 });
    toast.show();
}

/* ---------------------------------------------------------
   GridView: client-side search highlight
--------------------------------------------------------- */
function bindGridSearchHighlight() {
    $(document).on("keyup", "#txtSearchName", function () {
        var term = $(this).val().trim();
        $(".table-students tbody tr").each(function () {
            var $row = $(this);
            $row.find("td.searchable").each(function () {
                var original = $(this).data("original") || $(this).text();
                $(this).data("original", original);
                if (term.length > 0 && original.toLowerCase().indexOf(term.toLowerCase()) > -1) {
                    var re = new RegExp("(" + term.replace(/[.*+?^${}()|[\]\\]/g, "\\$&") + ")", "ig");
                    $(this).html(original.replace(re, "<mark class='search-highlight'>$1</mark>"));
                } else {
                    $(this).text(original);
                }
            });
        });
    });
}

/* ---------------------------------------------------------
   Print grid only
--------------------------------------------------------- */
function printStudentGrid() {
    window.print();
}

/* ---------------------------------------------------------
   Loading overlay show/hide (used around UpdatePanel triggers)
--------------------------------------------------------- */
function showLoader() { $("#appLoader").show(); }
function hideLoader() { $("#appLoader").hide(); }

/* ---------------------------------------------------------
   Dark mode toggle (session-only, no localStorage per policy)
--------------------------------------------------------- */
function toggleDarkMode() {
    $("body").toggleClass("dark-mode");
}
(function () {
    const email = "admin";
    const password = "Aaa@1234";

    function sleep(ms) { return new Promise(r => setTimeout(r, ms)); }

    async function waitSwaggerReady() {
        while (!window.ui?.getSystem) await sleep(200);

        const sys = window.ui.getSystem();

        while (
            !sys?.authActions?.authorize ||
            !sys?.specSelectors?.securityDefinitions ||
            !sys.specSelectors.securityDefinitions()?.size
        ) {
            await sleep(200);
        }

        return sys;
    }

    async function login() {
        const res = await fetch("/api/Dashboard/DashboardAuth/Login", {
            method: "POST",
            headers: {
                "Content-Type": "application/json",
                "accept": "*/*",
                "Accept-Language": "en",
            },
            body: JSON.stringify({
                email,
                password,
                session: { ip: "0.0.0.0", browserInfo: navigator.userAgent || "" }
            })
        });

        if (!res.ok) {
            console.error("Login failed:", res.status, await res.text().catch(() => ""));
            return null;
        }

        const data = await res.json();
        console.log("Login response:", data);
        return data?.token || null;
    }

    async function tryAuthorize(sys, value) {
        const defs = sys.specSelectors.securityDefinitions().toJS();
        console.log("SecurityDefinitions:", defs);

        sys.authActions.authorize({
            Bearer: {
                ...defs.Bearer,
                value
            }
        });

        await sleep(300);

        const state = sys.authSelectors.authorized().toJS();
        console.log("Authorized state:", state);
        return state && Object.keys(state).length > 0;
    }

    (async () => {
        const sys = await waitSwaggerReady();
        console.log("Swagger ready ✅");

        const token = await login();
        if (!token) return;

        if (await tryAuthorize(sys, token)) return console.log("Authorized with token only ✅");

        if (await tryAuthorize(sys, `Bearer ${token}`)) return console.log("Authorized with 'Bearer ' prefix ✅");

        if (typeof window.ui?.preauthorizeApiKey === "function") {
            window.ui.preauthorizeApiKey("Bearer", token);
            await sleep(300);
            console.log("Authorized state after preauthorizeApiKey:", sys.authSelectors.authorized().toJS());
        } else {
            console.warn("preauthorizeApiKey not available");
        }
    })();
})();



//(function () {
//    async function waitForSwaggerUI() {
//        if (!window.ui) {
//            setTimeout(waitForSwaggerUI, 500);
//            return;
//        }

//        addLoginButton();
//    }

//    function addLoginButton() {
//        const topbar = document.querySelector(".topbar .topbar-wrapper");
//        if (!topbar) {
//            setTimeout(addLoginButton, 500);
//            return;
//        }

//        const btn = document.createElement("button");
//        btn.innerText = "Login & Set Token";
//        btn.className = "btn authorize unlocked";
//        btn.style.marginLeft = "10px";
//        btn.style.cursor = "pointer";

//        btn.onclick = async () => {
//            try {
//                const email = prompt("Email:", "admin@qmindtech.com");
//                if (!email) return;

//                const password = prompt("Password:", "Admin@1234");
//                if (!password) return;

//                const res = await fetch("/api/auth/login", {
//                    method: "POST",
//                    headers: {
//                        "Content-Type": "application/json"
//                    },
//                    body: JSON.stringify({ email, password })
//                });

//                const data = await res.json();

//                if (!res.ok || !data?.success) {
//                    alert("Login failed: " + (data?.message ?? "Unknown error"));
//                    return;
//                }

//                const token = data?.user?.accessToken;
//                if (!token) {
//                    alert("Login success but token not found!");
//                    return;
//                }

//                if (window.ui.preauthorizeApiKey) {
//                    window.ui.preauthorizeApiKey("Bearer", token);
//                } else if (window.ui.authActions?.authorize) {
//                    window.ui.authActions.authorize({
//                        Bearer: {
//                            name: "Bearer",
//                            schema: { type: "http", scheme: "bearer", bearerFormat: "JWT" },
//                            value: token
//                        }
//                    });
//                }

//                alert("✅ Token set successfully in Swagger!");
//            } catch (err) {
//                console.error(err);
//                alert("Error: " + err.message);
//            }
//        };

//        topbar.appendChild(btn);
//    }

//    waitForSwaggerUI();
//})();

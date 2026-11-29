function resolveNotificationUrl(url) {
  const allowedPaths = ["/admin/basvurular", "/admin/muhasebe"];
  return allowedPaths.includes(url) ? url : "/admin/basvurular";
}

self.addEventListener("push", (event) => {
  let payload = {};
  try {
    payload = event.data ? event.data.json() : {};
  } catch {
    payload = {};
  }

  const title = payload.title || "Neye İhtiyaç Var";
  const body = payload.body || "Yeni bir işletme başvurusu var.";

  event.waitUntil(
    self.registration.showNotification(title, {
      body,
      icon: "/favicon.ico",
      data: { url: resolveNotificationUrl(payload.url) }
    })
  );
});

self.addEventListener("notificationclick", (event) => {
  event.notification.close();

  event.waitUntil((async () => {
    const destination = new URL(
      resolveNotificationUrl(event.notification.data?.url),
      self.location.origin
    );
    const clientsList = await clients.matchAll({
      type: "window",
      includeUncontrolled: true
    });

    for (const client of clientsList) {
      if (
        client.url.startsWith(destination.origin + "/admin/") &&
        "navigate" in client
      ) {
        try {
          const navigated = await client.navigate(destination.href);
          if (navigated) {
            return await navigated.focus();
          }
        } catch (error) {
          console.warn("Bildirim yönlendirmesi başarısız:", error);
        }
      }
    }

    return await clients.openWindow(destination.href);
  })());
});

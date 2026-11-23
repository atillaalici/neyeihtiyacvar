"use client";

import { useEffect, useRef, useState } from "react";
import Link from "next/link";
import { createPortal } from "react-dom";
import { Bell, CheckCheck } from "lucide-react";

import { apiBaseUrl } from "@/lib/api";
import { getAccessToken } from "@/lib/auth";

type NotificationItem = {
  id: string;
  eventType: string;
  title: string;
  message: string;
  link: string | null;
  isRead: boolean;
  createdAtUtc: string;
  readAtUtc: string | null;
};

type NotificationResponse = {
  unreadCount: number;
  items: NotificationItem[];
};

type MessageConversation = {
  id: string;
  customerUserId: string;
  businessName: string;
  customerName: string;
  unreadCount: number;
  lastMessageAtUtc: string | null;
  createdAtUtc: string;
  lastMessage: { body: string } | null;
};

export function NotificationBell() {
  const [open, setOpen] = useState(false);
  const [items, setItems] = useState<NotificationItem[]>([]);
  const [unreadCount, setUnreadCount] = useState(0);
  const [messageUnreadCount, setMessageUnreadCount] = useState(0);
  const [messageConversations, setMessageConversations] = useState<MessageConversation[]>([]);
  const totalUnreadCount = unreadCount + messageUnreadCount;
  const [loading, setLoading] = useState(false);
  const rootRef = useRef<HTMLDivElement | null>(null);
  const panelRef = useRef<HTMLDivElement | null>(null);
  const [mobile, setMobile] = useState(false);

  useEffect(() => {
    const query = window.matchMedia("(max-width: 767px)");
    const update = () => setMobile(query.matches);
    update();
    query.addEventListener("change", update);
    return () => query.removeEventListener("change", update);
  }, []);

  async function loadNotifications() {
    const token = getAccessToken();
    if (!token) {
      setItems([]);
      setUnreadCount(0);
      setMessageUnreadCount(0);
      setMessageConversations([]);
      return;
    }

    try {
      setLoading(true);

      const response = await fetch(
        `${apiBaseUrl}/api/notifications?take=20`,
        {
          headers: {
            Authorization: `Bearer ${token}`,
          },
          cache: "no-store",
        },
      );

      if (!response.ok) return;

      const data = (await response.json()) as NotificationResponse;
      setItems(data.items);
      setUnreadCount(data.unreadCount);
    } catch (error) {
      console.error("Bildirimler yüklenemedi:", error);
    } finally {
      setLoading(false);
    }
  }

  async function loadMessages() {
    const token = getAccessToken();
    if (!token) {
      setMessageUnreadCount(0);
      setMessageConversations([]);
      return;
    }

    try {
      const headers = { Authorization: `Bearer ${token}` };
      const [countResponse, storefrontResponse, needResponse] =
        await Promise.all([
          fetch(`${apiBaseUrl}/api/messages/unread-count`, {
            headers, cache: "no-store"
          }),
          fetch(`${apiBaseUrl}/api/messages/conversations`, {
            headers, cache: "no-store"
          }),
          fetch(`${apiBaseUrl}/api/need-messages/conversations`, {
            headers, cache: "no-store"
          })
        ]);

      if (countResponse.ok) {
        const data = await countResponse.json() as { unreadCount?: number };
        setMessageUnreadCount(data.unreadCount ?? 0);
      }

      if (storefrontResponse.ok && needResponse.ok) {
        const storefront = await storefrontResponse.json() as MessageConversation[];
        const needs = await needResponse.json() as MessageConversation[];
        const combined = [...storefront, ...needs];
        combined.sort((a, b) =>
          new Date(b.lastMessageAtUtc ?? b.createdAtUtc).getTime() -
          new Date(a.lastMessageAtUtc ?? a.createdAtUtc).getTime()
        );
        setMessageConversations(combined);
      }
    } catch (error) {
      console.error("Mesaj bildirimleri yüklenemedi:", error);
    }
  }

  useEffect(() => {
    // eslint-disable-next-line react-hooks/set-state-in-effect
    void loadNotifications();
    void loadMessages();

    const intervalId = window.setInterval(() => {
      // eslint-disable-next-line react-hooks/set-state-in-effect
    void loadNotifications();
    }, 10000);

    const messageIntervalId = window.setInterval(() => {
      if (document.visibilityState === "visible") void loadMessages();
    }, 5000);

    function handleMessagesChanged() {
      void loadMessages();
    }

    function handleAuthChanged() {
      // eslint-disable-next-line react-hooks/set-state-in-effect
    void loadNotifications();
    }

    function handlePointerDown(event: MouseEvent) {
      if (
        rootRef.current &&
        !rootRef.current.contains(event.target as Node) &&
        !panelRef.current?.contains(event.target as Node)
      ) {
        setOpen(false);
      }
    }

    window.addEventListener("messages-changed", handleMessagesChanged);
    window.addEventListener("auth-changed", handleAuthChanged);
    window.addEventListener("pointerdown", handlePointerDown);

    return () => {
      window.clearInterval(intervalId);
      window.clearInterval(messageIntervalId);
      window.removeEventListener("messages-changed", handleMessagesChanged);
      window.removeEventListener("auth-changed", handleAuthChanged);
      window.removeEventListener("pointerdown", handlePointerDown);
    };
  }, []);

  async function markRead(item: NotificationItem) {
    if (item.isRead) {
      setOpen(false);
      return;
    }

    const token = getAccessToken();
    if (!token) return;

    const response = await fetch(
      `${apiBaseUrl}/api/notifications/${item.id}/read`,
      {
        method: "POST",
        headers: {
          Authorization: `Bearer ${token}`,
        },
      },
    );

    if (response.ok) {
      setItems((current) =>
        current.map((entry) =>
          entry.id === item.id
            ? { ...entry, isRead: true }
            : entry,
        ),
      );

      setUnreadCount((current) => Math.max(0, current - 1));
    }

    setOpen(false);
  }

  async function markAllRead() {
    const token = getAccessToken();
    if (!token || unreadCount === 0) return;

    const response = await fetch(
      `${apiBaseUrl}/api/notifications/read-all`,
      {
        method: "POST",
        headers: {
          Authorization: `Bearer ${token}`,
        },
      },
    );

    if (!response.ok) return;

    setItems((current) =>
      current.map((item) => ({
        ...item,
        isRead: true,
      })),
    );

    setUnreadCount(0);
  }

  return (
    <div ref={rootRef} className={`relative ${open ? "z-[100]" : ""}`}>
      <button
        type="button"
        onClick={() => {
          setOpen((current) => !current);
          if (!open) {
            void loadNotifications();
            void loadMessages();
          }
        }}
        className="relative grid size-10 place-items-center rounded-md border border-input bg-background transition-colors hover:bg-accent"
        aria-label="Bildirimler"
      >
        <Bell className="size-5" />

        {totalUnreadCount > 0 && (
          <span className="absolute -right-1 -top-1 grid min-w-5 place-items-center rounded-full bg-red-600 px-1.5 text-[11px] font-bold leading-5 text-white">
            {totalUnreadCount > 99 ? "99+" : totalUnreadCount}
          </span>
        )}
      </button>

      {open && (
        mobile
          ? createPortal(
              <div
                ref={panelRef}
                className="fixed inset-x-3 top-20 z-[200] mx-auto max-h-[calc(100dvh-6rem)] w-auto max-w-[24rem] overflow-y-auto rounded-2xl border border-border bg-card shadow-xl"
              >
                <div className="flex justify-end border-b border-border p-2">
                  <button
                    type="button"
                    onClick={() => setOpen(false)}
                    className="rounded-md px-3 py-1 text-sm hover:bg-muted"
                    aria-label="Bildirimleri kapat"
                  >
                    Kapat
                  </button>
                </div>
                {renderPanelContent()}
              </div>,
              document.body
            )
          : (
        <div className="absolute right-0 top-12 z-[100] w-[min(92vw,24rem)] overflow-hidden rounded-2xl border border-border bg-card shadow-xl">
          {renderPanelContent()}
        </div>
          )
      )}
    </div>
  );

  function renderPanelContent() {
    return (
      <>
          <div className="flex items-center justify-between border-b border-border px-4 py-3">
            <div>
              <div className="font-semibold">Bildirimler</div>
              <div className="text-xs text-muted-foreground">
                {totalUnreadCount} okunmamış bildirim ve mesaj
              </div>
            </div>

            <button
              type="button"
              onClick={() => void markAllRead()}
              disabled={unreadCount === 0}
              className="inline-flex items-center gap-1.5 rounded-md px-2 py-1 text-xs font-medium text-primary disabled:opacity-40"
            >
              <CheckCheck className="size-4" />
              Tümünü Oku
            </button>
          </div>

          {messageConversations.some((conversation) => conversation.unreadCount > 0) && (
            <div className="border-b border-border">
              <div className="px-4 py-2 text-xs font-semibold text-muted-foreground">
                Okunmamış Mesajlar
              </div>
              {messageConversations
                .filter((conversation) => conversation.unreadCount > 0)
                .slice(0, 5)
                .map((conversation) => (
                  <Link
                    key={conversation.id}
                    href={`/mesajlarim?conversation=${encodeURIComponent(conversation.id)}`}
                    onClick={() => setOpen(false)}
                    className="flex items-center justify-between gap-3 px-4 py-3 text-sm hover:bg-muted"
                  >
                    <span className="min-w-0 truncate">
                      {conversation.businessName || conversation.customerName || "Yeni mesaj"}
                    </span>
                    <span className="rounded-full bg-red-600 px-2 py-0.5 text-xs font-bold text-white">
                      {conversation.unreadCount}
                    </span>
                  </Link>
                ))}
              <Link
                href="/mesajlarim"
                onClick={() => setOpen(false)}
                className="block px-4 py-2 text-center text-xs font-semibold text-primary hover:bg-muted"
              >
                Tüm mesajları göster
              </Link>
            </div>
          )}

          <div className="max-h-[28rem] overflow-y-auto">
            {loading && items.length === 0 ? (
              <div className="p-5 text-center text-sm text-muted-foreground">
                Bildirimler yükleniyor...
              </div>
            ) : items.length === 0 ? (
              <div className="p-6 text-center text-sm text-muted-foreground">
                Henüz bildirimin yok.
              </div>
            ) : (
              items.map((item) => (
                <Link
                  key={item.id}
                  href={
                    item.eventType === "new_matching_need"
                      ? "/panel"
                      : item.link || "#"
                  }
                  onClick={() => void markRead(item)}
                  className={`block border-b border-border px-4 py-3 transition-colors last:border-b-0 hover:bg-muted/50 ${
                    item.isRead ? "bg-background" : "bg-amber-50/60"
                  }`}
                >
                  <div className="flex items-start gap-3">
                    <span
                      className={`mt-1 size-2 shrink-0 rounded-full ${
                        item.isRead ? "bg-transparent" : "bg-primary"
                      }`}
                    />

                    <div className="min-w-0 flex-1">
                      <div className="text-sm font-semibold">
                        {item.title}
                      </div>

                      <p className="mt-1 text-sm leading-5 text-muted-foreground">
                        {item.message}
                      </p>

                      <div className="mt-2 text-xs text-muted-foreground">
                        {new Date(item.createdAtUtc).toLocaleString("tr-TR")}
                      </div>
                    </div>
                  </div>
                </Link>
              ))
            )}
          </div>
      </>
    );
  }
}

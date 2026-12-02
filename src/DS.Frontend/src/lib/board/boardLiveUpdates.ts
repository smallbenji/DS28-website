import { onBeforeUnmount } from "vue";
import type { HubConnection } from "@microsoft/signalr";

function useLiveConnection(join: (hub: HubConnection) => Promise<void>, onBoardChanged: (boardId: number) => void) {
    let connection: HubConnection | null = null;

    async function connect() {
        const { HubConnectionBuilder } = await import("@microsoft/signalr");
        const hub = new HubConnectionBuilder()
            .withUrl("/api/v1/boards/hub")
            .withAutomaticReconnect()
            .build();

        hub.on("boardChanged", (changedBoardId: number) => onBoardChanged(Number(changedBoardId)));
        hub.onreconnected(() => {
            void join(hub);
        });

        connection = hub;
        try {
            await hub.start();
            await join(hub);
        } catch {
            connection = null;
        }
    }

    onBeforeUnmount(() => {
        void connection?.stop();
    });

    return { connect };
}

export function useBoardLiveUpdates(boardId: number, onBoardChanged: () => void) {
    return useLiveConnection(
        (hub) => hub.invoke("JoinBoard", boardId),
        (changedBoardId) => {
            if (changedBoardId === boardId) onBoardChanged();
        }
    );
}

export function useMyBoardsLiveUpdates(onBoardsChanged: () => void) {
    let reloadTimer: ReturnType<typeof setTimeout> | null = null;

    onBeforeUnmount(() => {
        if (reloadTimer) clearTimeout(reloadTimer);
    });

    return useLiveConnection(
        (hub) => hub.invoke("JoinMyBoards"),
        () => {
            if (reloadTimer) clearTimeout(reloadTimer);
            reloadTimer = setTimeout(() => {
                reloadTimer = null;
                onBoardsChanged();
            }, 250);
        }
    );
}

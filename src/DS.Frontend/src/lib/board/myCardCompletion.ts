import { ref } from "vue";
import { useToast } from "@nuxt/ui/composables";
import type { MyCardDto } from "@/types";
import BoardService from "@/Services/BoardService";
import { useMeStore } from "@/Stores/MeStore";
import { useNotify } from "@/lib/notify";

export function useMyCardCompletion(reload: () => Promise<void>) {
    const boardService = new BoardService();
    const meStore = useMeStore();
    const notify = useNotify();
    const toast = useToast();
    const completingId = ref<number | null>(null);

    async function setCompletion(card: MyCardDto, completed: boolean) {
        const userId = meStore.Me?.id;
        const placement = card.placements[0];
        if (!userId || !placement) return false;

        completingId.value = Number(card.id);
        try {
            await boardService.setCompletion(Number(placement.boardId), Number(card.id), userId, completed);
            return true;
        } catch {
            notify.error("Klarmeldingen kunne ikke gemmes.");
            return false;
        } finally {
            completingId.value = null;
        }
    }

    async function toggleCompletion(card: MyCardDto) {
        const completed = !card.completedAt;
        if (!await setCompletion(card, completed)) return;

        await reload();
        if (!completed) return;

        toast.add({
            title: `DS-${card.id}: din del er klarmeldt`,
            description: "Kortet bliver i sin kolonne.",
            color: "success",
            icon: "i-lucide-circle-check",
            actions: [{
                label: "Fortryd",
                color: "neutral",
                variant: "outline",
                onClick: async () => {
                    if (await setCompletion(card, false)) await reload();
                }
            }]
        });
    }

    return { completingId, toggleCompletion };
}

export function currentCopenhagenDate() {
    return new Intl.DateTimeFormat("sv-SE", { timeZone: "Europe/Copenhagen" }).format(new Date());
}

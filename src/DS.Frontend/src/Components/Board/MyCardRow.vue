<template>
    <div
        class="relative grid cursor-pointer grid-cols-[auto_1fr_auto] items-center gap-3 border-b border-default py-2.5 pe-4 ps-4 last:border-b-0 hover:bg-elevated/50 focus-visible:outline-2 focus-visible:outline-primary"
        tabindex="0"
        :draggable="orderable"
        @click="emit('open', card)"
        @keydown.enter.self="emit('open', card)"
    >
        <span v-if="card.color" class="absolute inset-y-0 start-0 w-1" :style="{ backgroundColor: card.color }" aria-hidden="true" />
        <span v-if="dropIndicator" class="pointer-events-none absolute inset-x-0 h-0.5 bg-primary" :class="dropIndicator === 'before' ? 'top-0' : 'bottom-0'" aria-hidden="true" />

        <div class="flex items-center gap-1">
            <UIcon v-if="orderable" name="i-lucide-grip-vertical" class="hidden size-4 cursor-grab text-muted sm:block" aria-hidden="true" />
            <UTooltip :text="completionLabel">
                <UButton
                    :icon="isCompleted ? 'i-lucide-circle-check' : 'i-lucide-circle'"
                    :color="isCompleted ? 'success' : 'neutral'"
                    variant="ghost"
                    size="sm"
                    :loading="busy"
                    :aria-label="completionLabel"
                    :aria-pressed="isCompleted"
                    @click.stop="emit('toggleCompletion', card)"
                />
            </UTooltip>
        </div>

        <div class="min-w-0">
            <div class="flex flex-wrap items-center gap-1.5">
                <span class="font-mono text-xs text-muted">DS-{{ card.id }}</span>
                <span class="font-medium" :class="isFinished ? 'text-muted line-through' : 'text-highlighted'">{{ card.title }}</span>
                <UBadge v-if="primaryPlacement?.isEpic" label="Epic" icon="i-lucide-layers" color="primary" variant="subtle" size="sm" />
                <BoardTagBadge v-for="tag in primaryPlacement?.tags ?? []" :key="tag.id" :tag="tag" />
            </div>

            <div class="mt-1 flex flex-wrap items-center gap-x-3 gap-y-1 text-xs text-muted">
                <span v-for="placement in card.placements" :key="placement.boardId" class="inline-flex items-center gap-1 rounded-md border border-default px-1.5 py-px text-default">
                    <span class="size-1.5 rounded-full" :class="placement.isDoneColumn ? 'bg-success' : 'bg-primary'" aria-hidden="true" />
                    {{ placement.boardTitle }} · {{ placement.columnTitle }}
                </span>
                <span v-if="card.dueDate" class="flex items-center gap-1" :class="dueClass" :title="deadlineLabel">
                    <UIcon name="i-lucide-calendar" class="size-3.5" />
                    <span class="sr-only">{{ isOverdue ? 'Overskredet deadline:' : 'Deadline:' }}</span>
                    {{ dueText }}
                </span>
                <span v-if="Number(card.priority) > 0" class="flex items-center gap-0.5 font-medium text-error" title="Høj prioritet">
                    <UIcon name="i-lucide-arrow-up" class="size-3.5" />
                    Høj
                </span>
                <span v-else-if="Number(card.priority) < 0" class="flex items-center gap-0.5" title="Lav prioritet">
                    <UIcon name="i-lucide-arrow-down" class="size-3.5" />
                    Lav
                </span>
                <UBadge v-if="primaryPlacement?.epicTitle" :label="primaryPlacement.epicTitle" icon="i-lucide-layers" color="neutral" variant="outline" size="sm" class="max-w-48" :ui="{ label: 'truncate' }" />
                <UBadge v-if="waitingLabel" :label="waitingLabel" icon="i-lucide-link" color="warning" variant="subtle" size="sm" />
                <span v-if="pullRequestCount" class="flex items-center gap-1" :title="pullRequestCount === 1 ? '1 pull request' : `${pullRequestCount} pull requests`">
                    <UIcon name="i-lucide-git-pull-request" class="size-3.5" />
                    {{ pullRequestCount }}
                </span>
            </div>
        </div>

        <div v-if="orderable" class="flex flex-col">
            <UButton icon="i-lucide-chevron-up" color="neutral" variant="ghost" size="xs" :disabled="!canMoveUp" aria-label="Flyt op" @click.stop="emit('move', card, -1)" />
            <UButton icon="i-lucide-chevron-down" color="neutral" variant="ghost" size="xs" :disabled="!canMoveDown" aria-label="Flyt ned" @click.stop="emit('move', card, 1)" />
        </div>
        <UAvatarGroup v-else-if="otherAssignees.length" size="2xs" :max="3" class="hidden sm:flex">
            <UTooltip v-for="user in otherAssignees" :key="user.id" :text="`${user.firstName} ${user.lastName}${user.completedAt ? ' (klarmeldt)' : ''}`">
                <UAvatar
                    :src="user.profilePicture?.url"
                    :alt="`Også ansvarlig: ${user.firstName} ${user.lastName}`"
                    :chip="user.completedAt ? { color: 'success', position: 'bottom-right' } : undefined"
                    :text="`${user.firstName?.[0] ?? ''}${user.lastName?.[0] ?? ''}`.toLocaleUpperCase('da-DK')"
                />
            </UTooltip>
        </UAvatarGroup>
    </div>
</template>

<script setup lang="ts">
import { computed } from "vue";
import type { MyCardDto } from "@/types";
import { useMeStore } from "@/Stores/MeStore";
import BoardTagBadge from "@/Components/Board/BoardTagBadge.vue";

const props = defineProps<{
    card: MyCardDto;
    today: string;
    busy?: boolean;
    orderable?: boolean;
    canMoveUp?: boolean;
    canMoveDown?: boolean;
    dropIndicator?: "before" | "after" | null;
}>();
const emit = defineEmits<{ open: [card: MyCardDto]; toggleCompletion: [card: MyCardDto]; move: [card: MyCardDto, direction: -1 | 1] }>();

const meStore = useMeStore();

const shortDateFormat = new Intl.DateTimeFormat("da-DK", { day: "numeric", month: "short" });
const fullDateFormat = new Intl.DateTimeFormat("da-DK", { day: "numeric", month: "long", year: "numeric" });

const primaryPlacement = computed(() => props.card.placements[0] ?? null);
const isCompleted = computed(() => !!props.card.completedAt);
const isFinished = computed(() => isCompleted.value || props.card.placements.every((placement) => placement.isDoneColumn));
const completionLabel = computed(() => isCompleted.value ? "Træk din klarmelding tilbage" : "Klarmeld din del");
const otherAssignees = computed(() => props.card.assignees.filter((user) => user.id !== meStore.Me?.id));
const pullRequestCount = computed(() => props.card.placements.reduce((sum, placement) => sum + Number(placement.pullRequestCount), 0));

const unfinishedDependencies = computed(() => props.card.waitingOn.filter((dependency) => !dependency.isDone));
const waitingLabel = computed(() => {
    if (isFinished.value || unfinishedDependencies.value.length === 0) return "";
    if (unfinishedDependencies.value.length === 1) return `Venter på DS-${unfinishedDependencies.value[0]!.id}`;

    return `Venter på ${unfinishedDependencies.value.length} kort`;
});

const dueDate = computed(() => props.card.dueDate ? new Date(`${props.card.dueDate}T12:00:00`) : null);
const daysUntilDue = computed(() => props.card.dueDate ? Math.round((Date.parse(props.card.dueDate) - Date.parse(props.today)) / 86400000) : null);
const isOverdue = computed(() => !isFinished.value && daysUntilDue.value !== null && daysUntilDue.value < 0);
const isDueSoon = computed(() => !isFinished.value && daysUntilDue.value !== null && daysUntilDue.value >= 0 && daysUntilDue.value <= 1);
const deadlineLabel = computed(() => dueDate.value ? `${isOverdue.value ? "Overskredet deadline" : "Deadline"}: ${fullDateFormat.format(dueDate.value)}` : "");
const dueText = computed(() => {
    const days = daysUntilDue.value;
    const formatted = dueDate.value ? shortDateFormat.format(dueDate.value) : "";
    if (days === null || isFinished.value) return formatted;
    if (days < 0) return days === -1 ? "1 dag over" : `${-days} dage over`;
    if (days === 0) return "I dag";
    if (days === 1) return "I morgen";

    return formatted;
});
const dueClass = computed(() => {
    if (isOverdue.value) return "font-medium text-error";
    if (isDueSoon.value) return "font-medium text-warning";

    return "";
});
</script>

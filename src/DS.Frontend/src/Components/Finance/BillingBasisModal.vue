<template>
    <UModal
        v-model:open="open"
        :title="`Fakturagrundlag for ${group.groupName}`"
        description="Et gemt grundlag er et øjebliksbillede til fakturering uden for HQ. HQ har hverken sendt en faktura eller modtaget en betaling."
        :ui="{ content: 'max-w-3xl' }"
    >
        <template #body>
            <div class="flex flex-col gap-6">
                <section>
                    <h3 class="mb-2 font-semibold text-highlighted">{{ group.latestBasis ? "Aktuel beregning og seneste grundlag" : "Aktuel beregning" }}</h3>
                    <UTable :data="rows" :columns="columns" />
                </section>

                <UAlert
                    v-if="blockedReason"
                    color="warning"
                    variant="subtle"
                    icon="i-lucide-triangle-alert"
                    title="Grundlaget er ikke komplet og kan ikke gemmes"
                    :description="blockedReason"
                />

                <p v-if="unchanged" class="text-sm text-muted">Der er ingen ændringer siden det seneste grundlag.</p>

                <section>
                    <h3 class="mb-2 font-semibold text-highlighted">Gemte grundlag</h3>
                    <USkeleton v-if="loading" class="h-12" />
                    <UAlert v-else-if="error" color="error" variant="subtle" icon="i-lucide-circle-alert" title="Gemte grundlag kunne ikke hentes" :description="error" />
                    <p v-else-if="!bases.length" class="text-sm text-muted">Intet gemt grundlag</p>
                    <ul v-else class="divide-y divide-default">
                        <li v-for="basis in bases" :key="basis.id" class="flex flex-wrap items-start justify-between gap-2 py-2 text-sm">
                            <div>
                                <p class="font-medium text-highlighted">{{ savedAt.format(new Date(basis.createdAt)) }}</p>
                                <p class="text-muted">Gemt af {{ basis.createdByName || "ukendt bruger" }}</p>
                                <p class="text-muted">{{ basisSummary(basis) }}</p>
                            </div>
                            <span class="font-semibold tabular-nums text-highlighted">{{ currency.format(basis.totalAmountDkk) }}</span>
                        </li>
                    </ul>
                </section>
            </div>
        </template>

        <template #footer>
            <div class="flex w-full justify-end gap-2">
                <UButton color="neutral" variant="outline" label="Luk" @click="open = false" />
                <UButton
                    v-if="canManage"
                    icon="i-lucide-save"
                    label="Gem fakturagrundlag"
                    :loading="saving"
                    :disabled="blockedReason !== '' || unchanged"
                    @click="save"
                />
            </div>
        </template>
    </UModal>
</template>

<script setup lang="ts">
import { computed, ref, watch } from "vue";
import type { TableColumn } from "@nuxt/ui";
import ParticipantBillingService, { type BillingBasis, type ParticipantBillingGroup } from "@/Services/ParticipantBillingService";
import type { ParticipantPrices } from "@/Services/ParticipantPriceService";
import { getErrorMessage } from "@/lib/api";
import { useNotify } from "@/lib/notify";
import { signedAmount, signedCount } from "@/lib/billingChange";

interface BasisRow {
    label: string;
    count: string;
    price: string;
    amount: string;
    saved: string;
    difference: string;
}

const props = defineProps<{
    group: ParticipantBillingGroup;
    prices: ParticipantPrices;
    canManage: boolean;
}>();
const open = defineModel<boolean>("open", { required: true });
const emit = defineEmits<{ (e: "changed"): void }>();

const service = new ParticipantBillingService();
const notify = useNotify();
const bases = ref<BillingBasis[]>([]);
const loading = ref(false);
const saving = ref(false);
const error = ref("");

const currency = new Intl.NumberFormat("da-DK", { style: "currency", currency: "DKK", maximumFractionDigits: 0 });
const savedAt = new Intl.DateTimeFormat("da-DK", { dateStyle: "long", timeStyle: "short" });
const amountColumn = { class: { th: "text-right", td: "text-right tabular-nums" } };
const columns = computed<TableColumn<BasisRow>[]>(() => [
    { accessorKey: "label", header: "Prisgruppe" },
    { accessorKey: "count", header: "Antal", meta: amountColumn },
    { accessorKey: "price", header: "Pris", meta: amountColumn },
    { accessorKey: "amount", header: "Beløb", meta: amountColumn },
    ...(props.group.latestBasis
        ? [
            { accessorKey: "saved", header: "Seneste grundlag", meta: amountColumn },
            { accessorKey: "difference", header: "Forskel", meta: amountColumn }
        ]
        : [])
]);

const rows = computed<BasisRow[]>(() => {
    const { group, prices } = props;
    const basis = group.latestBasis;
    const change = group.change;

    return [
        {
            label: "Hel uge",
            count: String(group.fullWeekCount),
            price: money(prices.fullWeek),
            amount: money(group.fullWeekAmountDkk),
            saved: basis ? savedLine(String(basis.fullWeekCount), basis.fullWeekPriceDkk) : "",
            difference: change ? signedCount(change.fullWeekCount) : ""
        },
        {
            label: "Halv uge",
            count: String(group.halfWeekCount),
            price: money(prices.halfWeek),
            amount: money(group.halfWeekAmountDkk),
            saved: basis ? savedLine(String(basis.halfWeekCount), basis.halfWeekPriceDkk) : "",
            difference: change ? signedCount(change.halfWeekCount) : ""
        },
        {
            label: "Enkelte dage",
            count: dayCount(group),
            price: money(prices.day),
            amount: money(group.singleDayAmountDkk),
            saved: basis ? savedLine(dayCount(basis), basis.dayPriceDkk) : "",
            difference: change ? `${signedCount(change.singleDayScoutCount)} (${signedCount(change.singleDayCount)} dage)` : ""
        },
        {
            label: "I alt",
            count: "",
            price: "",
            amount: group.isMissingPrice ? "Ufuldstændig" : money(group.totalAmountDkk),
            saved: basis ? money(basis.totalAmountDkk) : "",
            difference: change ? signedAmount(change.amountDkk) : ""
        }
    ];
});

const unchanged = computed(() => props.group.change?.hasChanges === false);
const blockedReason = computed(() => {
    const reasons: string[] = [];
    if (props.group.scoutsWithoutDays > 0) {
        reasons.push(props.group.scoutsWithoutDays === 1 ? "1 spejder mangler dage." : `${props.group.scoutsWithoutDays} spejdere mangler dage.`);
    }
    if (props.group.isMissingPrice) reasons.push("Ikke alle priser, gruppen bruger, er fastsat.");

    return reasons.join(" ");
});

function money(value: number | null): string {
    return value === null ? "Ikke fastsat" : currency.format(value);
}

function dayCount(line: { singleDayScoutCount: number; singleDayCount: number }): string {
    return `${line.singleDayScoutCount} (${line.singleDayCount} ${line.singleDayCount === 1 ? "dag" : "dage"})`;
}

function savedLine(count: string, price: number | null): string {
    return price === null ? count : `${count} à ${currency.format(price)}`;
}

function basisSummary(basis: BillingBasis): string {
    const parts: string[] = [];
    if (basis.fullWeekCount > 0) parts.push(`Hel uge: ${basis.fullWeekCount} à ${money(basis.fullWeekPriceDkk)}`);
    if (basis.halfWeekCount > 0) parts.push(`Halv uge: ${basis.halfWeekCount} à ${money(basis.halfWeekPriceDkk)}`);
    if (basis.singleDayCount > 0) parts.push(`Enkelte dage: ${dayCount(basis)} à ${money(basis.dayPriceDkk)}`);

    return parts.join(" · ") || "Ingen deltagere";
}

async function loadBases() {
    loading.value = true;
    error.value = "";
    try {
        bases.value = await service.getBases(props.group.groupId);
    } catch (e) {
        error.value = getErrorMessage(e, "Prøv igen om lidt.");
    } finally {
        loading.value = false;
    }
}

async function save() {
    if (saving.value) return;

    saving.value = true;
    try {
        await service.saveBasis(props.group);
        notify.success("Fakturagrundlaget er gemt.");
        await loadBases();
    } catch (e) {
        notify.error(getErrorMessage(e, "Fakturagrundlaget kunne ikke gemmes."));
    } finally {
        saving.value = false;
        emit("changed");
    }
}

watch(open, isOpen => {
    if (!isOpen) return;

    bases.value = [];
    void loadBases();
}, { immediate: true });
</script>

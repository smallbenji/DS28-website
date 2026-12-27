<template>
    <UDashboardPanel id="finance-billing">
        <template #header>
            <UDashboardNavbar title="Fakturering">
                <template #leading>
                    <UDashboardSidebarCollapse />
                </template>
            </UDashboardNavbar>
        </template>

        <template #body>
            <div class="mx-auto flex w-full max-w-6xl flex-col gap-6">
                <div>
                    <h1 class="text-2xl font-semibold text-highlighted">Fakturering pr. gruppe</h1>
                    <p class="mt-1 text-muted">
                        Antal deltagere og beløb pr. gruppe ud fra spejdernes deltagelsesdage og deltagerpriserne. Kun spejdere med registrerede dage tæller med.
                    </p>
                </div>

                <div v-if="loading" aria-busy="true" class="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
                    <USkeleton v-for="index in 4" :key="index" class="h-28" />
                </div>

                <UAlert
                    v-else-if="error"
                    color="error"
                    variant="subtle"
                    icon="i-lucide-circle-alert"
                    title="Faktureringsoversigten kunne ikke hentes"
                    :description="error"
                >
                    <template #actions>
                        <UButton label="Prøv igen" color="error" variant="subtle" @click="load" />
                    </template>
                </UAlert>

                <UEmpty
                    v-else-if="!billing?.groups.length"
                    icon="i-lucide-receipt-text"
                    title="Der er ingen tilmeldte spejdere endnu"
                    description="Grupperne vises her, når de har oprettet spejdere i den endelige tilmelding."
                />

                <template v-else>
                    <UAlert
                        v-if="billing.totals.isMissingPrice"
                        color="warning"
                        variant="subtle"
                        icon="i-lucide-triangle-alert"
                        title="Ikke alle priser er fastsat"
                        description="Beløb for en pristype uden pris vises som &quot;Ikke fastsat&quot; og er ikke regnet med, så totalerne er ufuldstændige."
                    >
                        <template #actions>
                            <UButton label="Gå til deltagerpriser" color="warning" variant="subtle" to="/finance" />
                        </template>
                    </UAlert>

                    <UAlert
                        v-if="billing.totals.scoutsWithoutDays > 0"
                        color="warning"
                        variant="subtle"
                        icon="i-lucide-calendar-x"
                        :title="missingDaysLabel(billing.totals.scoutsWithoutDays)"
                        description="Spejdere uden registrerede dage tæller ikke med i antal og beløb, så tallene er ikke endelige. Grupperne udfylder dagene i den endelige tilmelding."
                    />

                    <div class="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
                        <UCard v-for="summary in summaries" :key="summary.label">
                            <h2 class="flex items-center gap-2 font-semibold text-highlighted">
                                <UIcon :name="summary.icon" class="size-4 text-muted" />
                                {{ summary.label }}
                            </h2>
                            <p class="mt-3 text-xl font-semibold tabular-nums text-highlighted">{{ summary.amount }}</p>
                            <p class="mt-1 text-sm text-muted">{{ summary.detail }}</p>
                        </UCard>
                    </div>

                    <UAlert
                        v-if="changedGroups.length"
                        color="info"
                        variant="subtle"
                        icon="i-lucide-git-compare-arrows"
                        :title="changedGroups.length === 1 ? '1 gruppe er ændret siden sit fakturagrundlag' : `${changedGroups.length} grupper er ændret siden deres fakturagrundlag`"
                        :description="changeDescription"
                    />

                    <UCard :ui="{ body: 'p-0 sm:p-0' }">
                        <template #header>
                            <h2 class="font-semibold text-highlighted">Grupper</h2>
                            <p class="text-sm text-muted">{{ priceSummary }}</p>
                        </template>

                        <UTable :data="billing.groups" :columns="columns" :get-row-id="getRowId" :meta="tableMeta">
                            <template #group-cell="{ row }">
                                <div class="flex min-w-40 flex-col gap-1 whitespace-normal">
                                    <span class="font-medium text-highlighted">{{ row.original.groupName }}</span>
                                    <span class="text-xs text-muted">
                                        Gruppenummer {{ row.original.groupId }} · {{ districtLabel(row.original.district) }}
                                    </span>
                                    <UBadge v-if="row.original.isDeleted" color="neutral" variant="subtle" label="Gruppen er slettet i HQ" class="self-start" />
                                    <UBadge
                                        v-if="row.original.scoutsWithoutDays > 0"
                                        color="warning"
                                        variant="subtle"
                                        icon="i-lucide-calendar-x"
                                        :label="missingDaysLabel(row.original.scoutsWithoutDays)"
                                        class="self-start"
                                    />
                                </div>
                            </template>
                            <template #fullWeek-cell="{ row }">
                                <div class="flex flex-col">
                                    <span class="font-medium">{{ countLabel(row.original.fullWeekCount) }}</span>
                                    <span :class="amountClass(row.original.fullWeekAmountDkk)">{{ formatAmount(row.original.fullWeekAmountDkk) }}</span>
                                </div>
                            </template>
                            <template #halfWeek-cell="{ row }">
                                <div class="flex flex-col">
                                    <span class="font-medium">{{ countLabel(row.original.halfWeekCount) }}</span>
                                    <span :class="amountClass(row.original.halfWeekAmountDkk)">{{ formatAmount(row.original.halfWeekAmountDkk) }}</span>
                                </div>
                            </template>
                            <template #singleDay-cell="{ row }">
                                <div class="flex flex-col">
                                    <span class="font-medium">{{ singleDayLabel(row.original) }}</span>
                                    <span :class="amountClass(row.original.singleDayAmountDkk)">{{ formatAmount(row.original.singleDayAmountDkk) }}</span>
                                </div>
                            </template>
                            <template #total-cell="{ row }">
                                <div class="flex flex-col items-end gap-1">
                                    <span class="font-semibold text-highlighted">{{ formatAmount(row.original.totalAmountDkk) }}</span>
                                    <UBadge v-if="row.original.isMissingPrice" color="warning" variant="subtle" label="Ufuldstændig" />
                                </div>
                            </template>
                            <template #change-cell="{ row }">
                                <div v-if="row.original.change" class="flex min-w-36 flex-col items-end gap-1">
                                    <template v-if="row.original.change.hasChanges">
                                        <span class="font-semibold text-highlighted">{{ signedAmount(row.original.change.amountDkk) }}</span>
                                        <span v-for="line in countChanges(row.original.change)" :key="line" class="text-xs text-muted">{{ line }}</span>
                                        <UBadge color="info" variant="subtle" icon="i-lucide-git-compare-arrows" label="Ændret" />
                                    </template>
                                    <span v-else class="text-sm text-muted">Uændret</span>
                                </div>
                                <span v-else class="text-sm text-muted">Intet at sammenligne med</span>
                            </template>
                            <template #basis-cell="{ row }">
                                <div class="flex min-w-40 flex-col items-end gap-1">
                                    <template v-if="row.original.latestBasis">
                                        <span class="font-medium">{{ formatAmount(row.original.latestBasis.totalAmountDkk) }}</span>
                                        <span class="text-xs text-muted">Gemt {{ formatDate(row.original.latestBasis.createdAt) }}</span>
                                    </template>
                                    <span v-else class="text-sm text-muted">Intet gemt grundlag</span>
                                    <UButton
                                        color="neutral"
                                        variant="outline"
                                        size="xs"
                                        icon="i-lucide-file-check"
                                        label="Fakturagrundlag"
                                        :aria-label="`Fakturagrundlag for ${row.original.groupName}`"
                                        @click="openBasis(row.original)"
                                    />
                                </div>
                            </template>
                        </UTable>
                    </UCard>
                </template>

                <BillingBasisModal
                    v-if="billing && selectedGroup"
                    v-model:open="basisOpen"
                    :group="selectedGroup"
                    :prices="billing.prices"
                    :can-manage="canManage"
                    @changed="refresh"
                />
            </div>
        </template>
    </UDashboardPanel>
</template>

<script setup lang="ts">
import { computed, onMounted, ref } from "vue";
import type { TableColumn } from "@nuxt/ui";
import ParticipantBillingService, { type ParticipantBilling, type ParticipantBillingGroup, type ParticipantBillingLine } from "@/Services/ParticipantBillingService";
import { districtLabel } from "@/types/group.types";
import { getErrorMessage } from "@/lib/api";
import { formatDate } from "@/lib/util";
import { countChanges, signedAmount } from "@/lib/billingChange";
import { usePermissions } from "@/lib/permissions";
import { AppRole } from "@/lib/roles";
import BillingBasisModal from "@/Components/Finance/BillingBasisModal.vue";

const service = new ParticipantBillingService();
const loading = ref(true);
const error = ref("");
const billing = ref<ParticipantBilling | null>(null);
const { hasAppRole } = usePermissions();
const canManage = computed(() => hasAppRole(AppRole.FinanceManage));
const basisOpen = ref(false);
const selectedGroupId = ref<number | null>(null);
const selectedGroup = computed(() => billing.value?.groups.find(group => group.groupId === selectedGroupId.value));

const amountColumn = { class: { th: "text-right", td: "text-right tabular-nums" } };
const columns: TableColumn<ParticipantBillingGroup>[] = [
    { id: "group", header: "Gruppe" },
    { id: "fullWeek", header: "Hel uge", meta: amountColumn },
    { id: "halfWeek", header: "Halv uge", meta: amountColumn },
    { id: "singleDay", header: "Enkelte dage", meta: amountColumn },
    { id: "total", header: "Aktuel total", meta: amountColumn },
    { id: "basis", header: "Gemt grundlag", meta: amountColumn },
    { id: "change", header: "Forskel", meta: amountColumn }
];
const tableMeta = { class: { tr: (row: { original: ParticipantBillingGroup }) => row.original.change?.hasChanges ? "bg-info/5" : "" } };
const currency = new Intl.NumberFormat("da-DK", {
    style: "currency",
    currency: "DKK",
    maximumFractionDigits: 0
});

const summaries = computed(() => {
    const totals = billing.value?.totals;
    if (!totals) return [];

    return [
        { label: "Hel uge", icon: "i-lucide-tent", amount: formatAmount(totals.fullWeekAmountDkk), detail: countLabel(totals.fullWeekCount) },
        { label: "Halv uge", icon: "i-lucide-calendar-range", amount: formatAmount(totals.halfWeekAmountDkk), detail: countLabel(totals.halfWeekCount) },
        { label: "Enkelte dage", icon: "i-lucide-calendar-days", amount: formatAmount(totals.singleDayAmountDkk), detail: singleDayLabel(totals) },
        {
            label: "I alt",
            icon: "i-lucide-receipt-text",
            amount: formatAmount(totals.totalAmountDkk),
            detail: totals.isMissingPrice ? "Ufuldstændig, ikke alle priser er fastsat" : countLabel(totals.fullWeekCount + totals.halfWeekCount + totals.singleDayScoutCount)
        }
    ];
});

const priceSummary = computed(() => {
    const prices = billing.value?.prices;
    if (!prices) return "";

    return `Priser: hel uge ${formatPrice(prices.fullWeek)}, halv uge ${formatPrice(prices.halfWeek)}, enkelt dag ${formatPrice(prices.day)} pr. dag.`;
});

const changedGroups = computed(() => billing.value?.groups.filter(group => group.change?.hasChanges) ?? []);
const changeDescription = computed(() => {
    const known = changedGroups.value.flatMap(group => group.change?.amountDkk ?? []);
    const unknown = changedGroups.value.length - known.length;
    const parts = known.length ? [`Samlet forskel er ${signedAmount(known.reduce((sum, amount) => sum + amount, 0))}`] : [];
    if (unknown > 0) parts.push(`${unknown === 1 ? "1 gruppe" : `${unknown} grupper`} kan ikke beregnes, fordi en pris mangler.`);
    parts.push("En eventuel korrektion af fakturaen sker uden for HQ.");

    return parts.join(" ");
});

function getRowId(row: ParticipantBillingGroup): string {
    return String(row.groupId);
}

function formatAmount(value: number | null): string {
    return value === null ? "Ikke fastsat" : currency.format(value);
}

function formatPrice(value: number | null): string {
    return value === null ? "ikke fastsat" : currency.format(value);
}

function amountClass(value: number | null): string {
    return value === null ? "text-sm text-warning" : "text-sm text-muted";
}

function countLabel(count: number): string {
    return `${count} ${count === 1 ? "deltager" : "deltagere"}`;
}

function singleDayLabel(line: ParticipantBillingLine): string {
    const days = `${line.singleDayCount} ${line.singleDayCount === 1 ? "dag" : "dage"}`;

    return `${countLabel(line.singleDayScoutCount)}, ${days}`;
}

function missingDaysLabel(count: number): string {
    return count === 1 ? "1 spejder mangler dage" : `${count} spejdere mangler dage`;
}

function openBasis(group: ParticipantBillingGroup) {
    selectedGroupId.value = group.groupId;
    basisOpen.value = true;
}

async function refresh() {
    try {
        billing.value = await service.get();
    } catch (e) {
        error.value = getErrorMessage(e, "Prøv igen om lidt.");
    }
}

async function load() {
    loading.value = true;
    error.value = "";
    await refresh();
    loading.value = false;
}

onMounted(load);
</script>

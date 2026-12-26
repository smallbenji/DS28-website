<template>
    <UDashboardPanel id="site-pages">
        <template #header>
            <UDashboardNavbar title="Hjemmeside">
                <template #leading>
                    <UDashboardSidebarCollapse />
                </template>
                <template #right>
                    <UButton v-if="tab === 'Faq'" icon="i-lucide-plus" label="Nyt spørgsmål" @click="faqItems?.openCreate()" />
                    <UButton v-else-if="tab !== 'Program'" icon="i-lucide-plus" :label="tab === 'News' ? 'Ny nyhed' : 'Ny side'" :to="{ path: '/site/new', query: { type: tab } }" />
                </template>
            </UDashboardNavbar>
        </template>

        <template #body>
            <div class="mx-auto flex w-full max-w-5xl flex-col gap-4">
                <UTabs v-model="tab" :items="tabs" :content="false" class="w-full" />

                <SiteFaqItems v-if="tab === 'Faq'" ref="faqItems" />

                <SiteProgramDays v-else-if="tab === 'Program'" />

                <template v-else>
                    <UAlert v-if="error" color="error" variant="subtle" icon="i-lucide-circle-alert" :title="error" :actions="[{ label: 'Prøv igen', color: 'error', variant: 'outline', onClick: load }]" />

                    <UCard :ui="{ body: 'p-0 sm:p-0' }">
                        <div v-if="loading" class="flex flex-col gap-3 p-4 sm:p-6">
                            <USkeleton v-for="index in 4" :key="index" class="h-10" />
                        </div>

                        <UTable v-else :data="filteredPages" :columns="columns">
                            <template #empty>
                                <p class="py-6 text-center text-muted">{{ type === 'News' ? 'Der er endnu ingen nyheder.' : 'Der er endnu ingen sider.' }}</p>
                            </template>
                        </UTable>
                    </UCard>
                </template>
            </div>
        </template>
    </UDashboardPanel>
</template>

<script setup lang="ts">
import { computed, h, onMounted, ref, resolveComponent, useTemplateRef, watch } from "vue";
import { useRoute, useRouter } from "vue-router";
import type { TableColumn, TabsItem } from "@nuxt/ui";
import SitePageService, { type SitePageListItem, type SitePageType } from "@/Services/SitePageService";
import { getErrorMessage } from "@/lib/api";
import { formatSiteDateTime } from "@/lib/site";
import SiteFaqItems from "@/Components/Site/SiteFaqItems.vue";
import SiteProgramDays from "@/Components/Site/SiteProgramDays.vue";

const UBadge = resolveComponent("UBadge");
const ULink = resolveComponent("ULink");

const service = new SitePageService();
const route = useRoute();
const router = useRouter();

const tabs: TabsItem[] = [
    { label: "Sider", value: "Page", icon: "i-lucide-file-text" },
    { label: "Nyheder", value: "News", icon: "i-lucide-newspaper" },
    { label: "Program", value: "Program", icon: "i-lucide-calendar-days" },
    { label: "HQ FAQ", value: "Faq", icon: "i-lucide-circle-help" }
];

type SiteTab = SitePageType | "Program" | "Faq";

function tabFromQuery(value: unknown): SiteTab {
    return value === "News" || value === "Program" || value === "Faq" ? value : "Page";
}

const tab = ref<SiteTab>(tabFromQuery(route.query.type));
const type = computed<SitePageType>(() => tab.value === "News" ? "News" : "Page");
const faqItems = useTemplateRef<{ openCreate: () => void }>("faqItems");
const pages = ref<SitePageListItem[]>([]);
const loading = ref(true);
const error = ref("");

const filteredPages = computed(() => {
    const list = pages.value.filter((page) => page.type === type.value);
    if (type.value === "News") return [...list].sort((a, b) => (b.publishedAt ?? b.updatedAt).localeCompare(a.publishedAt ?? a.updatedAt));

    return [...list].sort((a, b) => (a.menuOrder ?? Number.MAX_SAFE_INTEGER) - (b.menuOrder ?? Number.MAX_SAFE_INTEGER) || a.title.localeCompare(b.title, "da"));
});

const columns = computed<TableColumn<SitePageListItem>[]>(() => {
    const result: TableColumn<SitePageListItem>[] = [
        {
            accessorKey: "title",
            header: "Titel",
            cell: ({ row }) => h(ULink, { to: `/site/${row.original.id}`, class: "font-medium text-highlighted hover:underline" }, () => row.original.title)
        },
        {
            accessorKey: "slug",
            header: "Adresse",
            cell: ({ row }) => h("span", { class: "font-mono text-sm text-muted" }, `/${row.original.slug}`)
        },
        {
            accessorKey: "status",
            header: "Status",
            cell: ({ row }) => h(UBadge, {
                label: row.original.status === "Published" ? "Udgivet" : "Kladde",
                color: row.original.status === "Published" ? "success" : "neutral",
                variant: "subtle"
            })
        }
    ];

    if (type.value === "Page") {
        result.push({
            accessorKey: "menuOrder",
            header: "Menu",
            cell: ({ row }) => row.original.menuOrder == null ? "Ikke i menuen" : `Nr. ${row.original.menuOrder}`
        });
    } else {
        result.push({
            accessorKey: "publishedAt",
            header: "Udgivet",
            cell: ({ row }) => row.original.publishedAt ? formatSiteDateTime(row.original.publishedAt) : "-"
        });
    }

    result.push({
        accessorKey: "updatedAt",
        header: "Senest ændret",
        cell: ({ row }) => formatSiteDateTime(row.original.updatedAt)
    });

    return result;
});

watch(tab, (value) => {
    void router.replace({ query: { ...route.query, type: value } });
});

async function load() {
    loading.value = true;
    error.value = "";
    try {
        pages.value = await service.list();
    } catch (e) {
        error.value = getErrorMessage(e, "Siderne kunne ikke hentes. Prøv igen.");
    } finally {
        loading.value = false;
    }
}

onMounted(load);
</script>

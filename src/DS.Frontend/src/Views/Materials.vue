<template>
    <UDashboardPanel id="materials">
        <template #header>
            <UDashboardNavbar title="Materialer">
                <template #leading>
                    <UDashboardSidebarCollapse />
                </template>
            </UDashboardNavbar>
        </template>

        <template #body>
            <div class="mx-auto flex w-full max-w-3xl flex-col gap-4">
                <template v-if="loading">
                    <USkeleton v-for="index in 3" :key="index" class="h-14" />
                </template>

                <UEmpty v-else-if="materials.length === 0" icon="i-lucide-package" title="Der er ingen materialer endnu." />

                <UCard v-for="material in materials" :key="material.id">
                    <div class="flex flex-wrap items-center justify-between gap-4">
                        <div class="flex min-w-0 flex-1 items-center gap-3">
                            <div class="rounded-md bg-primary/10 p-2">
                                <UIcon name="i-lucide-package" class="size-5 text-primary" />
                            </div>
                            <h2 class="min-w-0 truncate font-semibold text-highlighted">{{ material.name }}</h2>
                        </div>
                        <span class="text-sm text-muted">{{ currency.format(material.price) }}</span>
                        <UButton
                            v-if="material.url"
                            :to="material.url"
                            target="_blank"
                            rel="noopener noreferrer"
                            color="neutral"
                            variant="ghost"
                            icon="i-lucide-external-link"
                            :aria-label="`Åbn link til ${material.name}`"
                        />
                    </div>
                </UCard>
            </div>
        </template>
    </UDashboardPanel>
</template>

<script setup lang="ts">
import { onMounted, ref } from "vue";
import MaterialService from "@/Services/MaterialService";
import type { MaterialDto } from "@/types";

const service = new MaterialService();

const currency = new Intl.NumberFormat("da-DK", {
    style: "currency",
    currency: "DKK"
});

const materials = ref<MaterialDto[]>([]);
const loading = ref(true);

onMounted(async () => {
    try {
        materials.value = await service.getMaterials();
    } finally {
        loading.value = false;
    }
});
</script>

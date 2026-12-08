using DS.Application.Data;
using DS.Domain.DTOs;
using DS.Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace DS.Application.Services.Site
{
    public class SiteStaffAreaService(IDataDbContext dataDb)
    {
        private const int MaxPublicNameLength = 200;
        private const int MaxOpenSpots = 99;
        private const string NotFoundMessage = "Stillingen findes ikke.";

        public async Task<List<SiteStaffAreaDto>> GetAreas()
        {
            return await dataDb.SiteStaffAreas
                .AsNoTracking()
                .Where(area => area.Position.DeletedAt == null)
                .OrderBy(area => area.SortOrder)
                .ThenBy(area => area.PublicName)
                .Select(area => new SiteStaffAreaDto
                {
                    PositionId = area.PositionId,
                    PublicName = area.PublicName,
                    SortOrder = area.SortOrder,
                    LogoFileId = area.LogoFileId,
                    LogoPublicId = area.LogoFile != null ? area.LogoFile.PublicId : null,
                    OpenSpots = area.OpenSpots
                })
                .ToListAsync();
        }

        public async Task<ServiceResult<SiteStaffAreaDto>> SetArea(int positionId, SiteStaffAreaUpsertDto data)
        {
            if (data == null) return new ServiceResult(ServiceOutcome.Invalid, "Angiv udvalgets oplysninger.");

            var position = await dataDb.OrgPositions.SingleOrDefaultAsync(candidate => candidate.Id == positionId);
            if (position == null) return new ServiceResult(ServiceOutcome.NotFound, NotFoundMessage);

            var publicName = data.PublicName?.Trim() ?? "";
            if (position.IsSystem) return new ServiceResult(ServiceOutcome.Invalid, "Systemstillingen kan ikke være et udvalg.");
            if (position.PaForPositionId != null) return new ServiceResult(ServiceOutcome.Invalid, "En personlig assistent kan ikke være et udvalg.");
            if (publicName.Length == 0) return new ServiceResult(ServiceOutcome.Invalid, "Angiv udvalgets navn på hjemmesiden.");
            if (publicName.Length > MaxPublicNameLength) return new ServiceResult(ServiceOutcome.Invalid, $"Navnet må højst være {MaxPublicNameLength} tegn.");
            if (data.SortOrder < 0) return new ServiceResult(ServiceOutcome.Invalid, "Rækkefølgen skal være 0 eller større.");
            if (data.OpenSpots is < 1 or > MaxOpenSpots) return new ServiceResult(ServiceOutcome.Invalid, $"Ledige pladser skal være mellem 1 og {MaxOpenSpots}, eller tom.");

            if (data.LogoFileId != null)
            {
                var logoExists = await dataDb.StoredFiles.AnyAsync(file => file.Id == data.LogoFileId && file.IsPublic && file.Purpose == FilePurpose.SiteImage);
                if (!logoExists) return new ServiceResult(ServiceOutcome.Invalid, "Logoet findes ikke eller er ikke et billede til hjemmesiden.");
            }

            var area = await dataDb.SiteStaffAreas.SingleOrDefaultAsync(candidate => candidate.PositionId == positionId);
            if (area == null)
            {
                area = new SiteStaffArea { PositionId = positionId };
                dataDb.SiteStaffAreas.Add(area);
            }

            area.PublicName = publicName;
            area.SortOrder = data.SortOrder;
            area.LogoFileId = data.LogoFileId;
            area.OpenSpots = data.OpenSpots;
            await dataDb.SaveChangesAsync();

            var saved = (await GetAreas()).Single(candidate => candidate.PositionId == positionId);

            return new ServiceResult<SiteStaffAreaDto>(ServiceOutcome.Success, saved);
        }

        public async Task<ServiceResult> RemoveArea(int positionId)
        {
            var area = await dataDb.SiteStaffAreas.SingleOrDefaultAsync(candidate => candidate.PositionId == positionId);
            if (area == null) return new ServiceResult(ServiceOutcome.NotFound, "Stillingen er ikke et udvalg.");

            dataDb.SiteStaffAreas.Remove(area);
            await dataDb.SaveChangesAsync();

            return new ServiceResult(ServiceOutcome.Success);
        }
    }
}

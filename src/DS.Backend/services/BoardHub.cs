using DS.Application.Services.Boards;
using DS.Domain;
using DS.Domain.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace DS.Backend.Services
{
    [Authorize]
    public class BoardHub(BoardService boardService, UserManager<User> userManager) : Hub
    {
        public async Task JoinBoard(int boardId)
        {
            if (!await boardService.VisibleBoards(GetActor()).AnyAsync(board => board.Id == boardId)) return;

            await Groups.AddToGroupAsync(Context.ConnectionId, GroupName(boardId));
        }

        public async Task JoinMyBoards()
        {
            var boardIds = await boardService.VisibleBoards(GetActor()).Select(board => board.Id).ToListAsync();
            foreach (var boardId in boardIds)
            {
                await Groups.AddToGroupAsync(Context.ConnectionId, GroupName(boardId));
            }
        }

        private BoardActor GetActor()
        {
            return new BoardActor(
                userManager.GetUserId(Context.User),
                Context.User.IsInRole(nameof(AppGroups.SysAdmin)) || Context.User.IsInRole(nameof(AppGroups.CampAdmin)));
        }

        public static string GroupName(int boardId)
        {
            return $"board-{boardId}";
        }
    }
}

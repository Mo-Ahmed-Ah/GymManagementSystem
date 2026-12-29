using AutoMapper;
using GymManagementSystem.BLL.Common;
using GymManagementSystem.BLL.Services.MembershipServices.Interfaces;
using GymManagementSystem.BLL.Services.MembersServices.Interfaces;
using GymManagementSystem.BLL.Services.PlansServices.Interfaces;
using GymManagementSystem.BLL.ViewModels.MembershipViewModels;
using GymManagementSystem.DAl.Models;
using GymManagementSystem.DAL.Models;
using GymManagementSystem.DAL.Repositories.Interfaces;

namespace GymManagementSystem.BLL.Services.MembershipServices.Classes;

public class MembershipServices : IMembershipServices
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMemberServices _memberServices;
    private readonly IPlanServices _planServices;
    private readonly IMapper _mapper;

    public MembershipServices(IUnitOfWork unitOfWork, IPlanServices planServices, IMemberServices memberServices, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _planServices = planServices;
        _memberServices = memberServices;
        _mapper = mapper;
    }

    public async Task<Result> CreateAsync(CreateMemberShipViewModel model, CancellationToken cancellationToken = default)
    {
        if (model is null)
            return Result.Validation("Model Is Null");

        var isMemberFound = _unitOfWork.MemberRepository.GetAll().Any(m => m.Id == model.MemberId);

        if (!isMemberFound)
            return Result.NotFound($"Can Not Found Any Member With Id {model.MemberId}");

        var plan = await _unitOfWork.GetRepository<Plan>().GetByIdAsync(model.PlanId);

        if (plan is null)
            return Result.NotFound($"Can Not Found Any Plan With Id {model.PlanId}");

        if (!plan.IsActive)
            return Result.Fail($"The Plan {plan.Name} Is Not Active");

        var isMemberHasActivePlan = await _unitOfWork.MembershipRepository.AnyAsync(
            m => m.MemberId == model.MemberId
                 && m.CreatedAt <= DateTime.Now
                 && m.EndDate > DateTime.Now);

        if (isMemberHasActivePlan)
            return Result.Fail($"The Member Already has Active Plan");

        var memberShipVM = _mapper.Map<MemberShip>(model);

        memberShipVM.EndDate = DateTime.Now.AddDays(plan.DurationDays);

        await _unitOfWork.MembershipRepository.AddAsync(memberShipVM);

        if (await _unitOfWork.SaveChangesAsync() > 0)
            return Result.Ok();

        return Result.Fail("Internal Server Error");
    }

    public async Task<Result> DeleteActiveMemberShipAsync(int? memberShipId, CancellationToken cancellationToken = default)
    {
        if (memberShipId == null)
            return Result.Validation("Membership Id Is Null");
        var membership = await _unitOfWork.MembershipRepository.GetByIdAsync(memberShipId.Value);
        if (membership is null)
            return Result.NotFound($"Can Not Found Membership Whit This Id {memberShipId}");
        if (membership.EndDate < DateTime.Now)
            return Result.Fail("The Membership Is Expired", ResultKind.Conflict);
        await _unitOfWork.MembershipRepository.DeleteAsync(membership);
        if (await _unitOfWork.SaveChangesAsync() > 0)
            return Result.Ok();
        return Result.Fail("Internal Server Error");
    }

    public async Task<Result> RenewAsync(int? memberShipId, CancellationToken cancellationToken = default)
    {
        if (memberShipId == null)
            return Result.Validation("Membership Id Is Null");

        var membership = await _unitOfWork.MembershipRepository.GetByIdAsync(memberShipId.Value);
        if (membership is null)
            return Result.NotFound($"Can Not Found Membership Whit This Id {memberShipId}");

        var plan = await _unitOfWork.GetRepository<Plan>().GetByIdAsync(membership.PlanId);
        if (plan is null || plan.IsDeleted)
            return Result.Fail("The plan for this membership no longer exists, so it cannot be renewed.");
        if (!plan.IsActive)
            return Result.Fail($"The Plan {plan.Name} Is Not Active");
        if (plan.DurationDays <= 0)
            return Result.Fail("The plan has no duration set, so it cannot be renewed.");

        // Renewing a running membership adds a full plan period on top of its current end
        // date; renewing an expired one starts counting from today so the member does not
        // pay for days that already passed.
        var from = membership.EndDate > DateTime.Now ? membership.EndDate : DateTime.Now;
        membership.EndDate = from.AddDays(plan.DurationDays);
        membership.UpdateAt = DateTime.Now;

        await _unitOfWork.MembershipRepository.UpdateAsync(membership);
        if (await _unitOfWork.SaveChangesAsync() > 0)
            return Result.Ok();
        return Result.Fail("Internal Server Error");
    }

    public async Task<Result> EndAsync(int? memberShipId, CancellationToken cancellationToken = default)
    {
        if (memberShipId == null)
            return Result.Validation("Membership Id Is Null");

        var membership = await _unitOfWork.MembershipRepository.GetByIdAsync(memberShipId.Value);
        if (membership is null)
            return Result.NotFound($"Can Not Found Membership Whit This Id {memberShipId}");
        if (membership.EndDate <= DateTime.Now)
            return Result.Fail("The Membership Is Already Expired", ResultKind.Conflict);

        // Ending keeps the record and its history; only the end date moves to now, so the
        // member can be given a new membership straight away.
        membership.EndDate = DateTime.Now;
        membership.UpdateAt = DateTime.Now;

        await _unitOfWork.MembershipRepository.UpdateAsync(membership);
        if (await _unitOfWork.SaveChangesAsync() > 0)
            return Result.Ok();
        return Result.Fail("Internal Server Error");
    }

    public async Task<PagedList<MembershipViewModel>> GetMembershipsPageAsync(
        string? search, string? state, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        if (page < 1) page = 1;
        if (pageSize is < 1 or > 100) pageSize = 12;

        var (items, total) = await _unitOfWork.MembershipRepository
            .GetPageWithRelatedDataAsync(search, state, page, pageSize, cancellationToken);

        return new PagedList<MembershipViewModel>
        {
            Items = _mapper.Map<List<MembershipViewModel>>(items),
            Page = page,
            PageSize = pageSize,
            TotalCount = total,
            Search = search,
            Filter = state
        };
    }

    public async Task<IEnumerable<MembershipViewModel>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var memberships = await _unitOfWork.MembershipRepository
                                           .GetAllMembershipsWithRelatedDataAsync(m => m.EndDate > DateTime.Now, cancellationToken);

        return _mapper.Map<IEnumerable<MembershipViewModel>>(memberships);
    }
}

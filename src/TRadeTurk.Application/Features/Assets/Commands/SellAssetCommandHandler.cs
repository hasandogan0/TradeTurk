using MediatR;
using TRadeTurk.Application.Common;
using TRadeTurk.Application.Common.Interfaces;
using TRadeTurk.Application.DTOs;
using TRadeTurk.Domain.Entities;
using TRadeTurk.Domain.Enums;
using TRadeTurk.Application.Features.Orders;
using TRadeTurk.Domain.Exceptions;

namespace TRadeTurk.Application.Features.Assets.Commands;

public class SellAssetCommandHandler : IRequestHandler<SellAssetCommand, TransactionResultDto>
{
    private readonly IRepository<Wallet> _walletRepository;
    private readonly IRepository<Asset> _assetRepository;
    private readonly IRepository<Transaction> _transactionRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPriceProviderContext _priceProviderContext;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly IAuditService _auditService;
    private readonly IRepository<Order> _orderRepository;

    public SellAssetCommandHandler(
        IRepository<Wallet> walletRepository,
        IRepository<Asset> assetRepository,
        IRepository<Transaction> transactionRepository,
        IUnitOfWork unitOfWork,
        IPriceProviderContext priceProviderContext,
        ICurrentUserContext currentUserContext,
        IAuditService auditService,
        IRepository<Order> orderRepository)
    {
        _walletRepository = walletRepository;
        _assetRepository = assetRepository;
        _transactionRepository = transactionRepository;
        _unitOfWork = unitOfWork;
        _priceProviderContext = priceProviderContext;
        _currentUserContext = currentUserContext;
        _auditService = auditService;
        _orderRepository = orderRepository;
    }

    public async Task<TransactionResultDto> Handle(SellAssetCommand request, CancellationToken cancellationToken)
    {
        var userId = _currentUserContext.UserId ?? throw new UnauthorizedAccessException("Oturum bulunamadi.");
        var symbol = request.Symbol.Trim().ToUpperInvariant();
        var wallet = (await _walletRepository.FindAsync(w => w.UserId == userId, cancellationToken)).FirstOrDefault();

        if (wallet == null)
        {
            return new TransactionResultDto { IsSuccess = false, Message = "Cuzdan bulunamadi." };
        }

        var asset = (await _assetRepository.FindAsync(
            a => a.UserId == userId && a.WalletId == wallet.Id && a.Symbol == symbol,
            cancellationToken)).FirstOrDefault();

        if (asset == null || asset.Amount < request.Amount)
        {
            return new TransactionResultDto { IsSuccess = false, Message = "Yetersiz kripto varlik." };
        }

        var actualPrice = await _priceProviderContext.GetMarketTradePriceAsync(symbol, cancellationToken);
        if (actualPrice <= 0)
        {
            return new TransactionResultDto { IsSuccess = false, Message = "Guncel fiyat alinamadi." };
        }

        var slippagePercentage = (decimal)(Random.Shared.NextDouble() * (0.002 - 0.0005) + 0.0005);
        var executedPrice = actualPrice * (1 - slippagePercentage);

        if (request.MaxSlippagePercent.HasValue && request.RequestedPrice > 0)
        {
            var deviationPercent = Math.Abs(executedPrice - request.RequestedPrice) / request.RequestedPrice * 100m;
            if (deviationPercent > request.MaxSlippagePercent.Value)
            {
                return new TransactionResultDto { IsSuccess = false, Message = "Fiyat izin verilen kayma toleransinin disina cikti. Lutfen tekrar deneyin." };
            }
        }

        var reservations = await OrderReservations.LoadAsync(_orderRepository, userId, null, cancellationToken);
        var slippageDifference = request.RequestedPrice - executedPrice;

        if (asset.Amount - reservations.ReservedAsset(symbol) < request.Amount)
        {
            return new TransactionResultDto { IsSuccess = false, Message = "Yetersiz kripto varlik (bekleyen emirler dahil)." };
        }

        var revenue = request.Amount * executedPrice;
        var commission = revenue * TradingConstants.CommissionRate;
        var netFiatAddition = revenue - commission;

        try
        {
            asset.DeductAmount(request.Amount);
            _assetRepository.Update(asset);

            wallet.AddFiat(netFiatAddition);
            _walletRepository.Update(wallet);

            var transaction = new Transaction(userId, wallet.Id, TransactionType.Sell, symbol, request.Amount, executedPrice, commission, slippageDifference);
            transaction.MarkAsCompleted();
            await _transactionRepository.AddAsync(transaction, cancellationToken);

            await _auditService.StageAsync(userId, $"Sell {symbol}", cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return new TransactionResultDto
            {
                IsSuccess = true,
                Message = "Satis basariyla gerceklesti.",
                TransactionId = transaction.Id,
                ExecutedPrice = executedPrice,
                CommissionUsed = commission,
                SlippageAmount = slippageDifference
            };
        }
        catch (DomainException ex)
        {
            return new TransactionResultDto { IsSuccess = false, Message = ex.Message };
        }
    }
}

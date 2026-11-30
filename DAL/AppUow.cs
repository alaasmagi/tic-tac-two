using Base.DataAccess.EF;

namespace DAL;

public class AppUow(AppDbContext uowDbContext) : BaseUow<AppDbContext>(uowDbContext);

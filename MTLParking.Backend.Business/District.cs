namespace MTLParking.Backend.Business;

public record District(string Name, IEnumerable<ParkingPost> Posts, IEnumerable<Street> Streets, bool AreParkingPostsUnprecise);

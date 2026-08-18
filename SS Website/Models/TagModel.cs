namespace SS_Website.Models
{
    public class TagModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty; 
        public ICollection<TopicModel> Topics { get; set; } = new List<TopicModel>(); // Nav property
    }

}

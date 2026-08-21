export interface BandDto {
  mbId: string;
  name: string;
  founded: string | null;
  dissolved: string | null;
  joinDate: string | null;
  leaveDate: string | null;
}

export interface ArtistDto {
  mbId: string;
  name: string;
  birthDate: string | null;
  imageUrl: string | null;
  fetchedAt: string;
  bands: BandDto[];
}

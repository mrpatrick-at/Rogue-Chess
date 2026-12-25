shader_type canvas_item;

// --- Consts ---
const int BoardSize = 8;
const float BorderWidth = 0.5;
const vec2 SpriteSize = vec2(1.0 / 6.0, 1.0 / 2.0);

// --- Spritesheet ---
uniform sampler2D SpriteSheet : filter_nearest;

// --- Color Vars ---
uniform vec4 BrightTileColor = vec4(1, 1, 1, 1);
uniform vec4 DarkTileColor = vec4(0, 0, 0, 1);
uniform vec4 BoardEdgeColor = vec4(0, 0, 0, 1);

const vec4 OverlayColors[5] = vec4[5](
	vec4(0.0, 0.0, 0.0, 0.0), // None
	vec4(0.0, 0.0, 1.0, 0.4), // Hover
	vec4(0.2, 1.0, 0.2, 0.4), // Moves
	vec4(0.9, 0.0, 0.0, 0.4), // Captures
	vec4(0.9, 0.0, 0.0, 0.4) // Checks
);

// --- Piece Vars ---
uniform int PiecePosistions[64];
uniform float PieceOffsets[64];

// Tile Highlighting
uniform int TileStates[64];

//void vertex() {
	//VERTEX.y *= -1.;
//}

vec4 GetSprite(int PieceId, vec2 SpriteUv) {
	
	
	vec2 SpriteIndex = vec2(
		float(PieceId % 6), // Piece Type
		float(PieceId / 6) // Piece Color
	);

	vec2 AtlasUv =
		SpriteUv * SpriteSize +
		SpriteIndex * SpriteSize;

	return texture(SpriteSheet, AtlasUv);
}

void fragment() {
	// Board Coordinates
	vec2 BoardUv = UV * float(9);
	
	vec2 GridPos = floor(BoardUv - BorderWidth);
	vec2 LocalUv = fract(BoardUv - BorderWidth);
	int ArrayIndex = int(GridPos.x + GridPos.y * 8.0);
	
	vec4 FinalColor;
	//vec2 GridPos = floor(BoardUv) - vec2(1);
	
	if(GridPos.x == -1. || GridPos.x == 8. || GridPos.y == 8.) {
		// Left, Right and Bottom Edges. Color in then end
		
		FinalColor = BoardEdgeColor;
		
	} else {
		if (GridPos.y == -1.) {
			// Top Edge. Color in then skip to Below Piece Sprite
			
			FinalColor = BoardEdgeColor;
			
		} else {
			// Inside Board. Color as normal
			
			// --- Checkerboard Pattern ---
			float IsDarkTile = mod(GridPos.x + GridPos.y, 2.0);
			
			FinalColor = mix(BrightTileColor, DarkTileColor, IsDarkTile);
			
			// --- Tile Overlay ---
			int CurrentState = TileStates[ArrayIndex];
			vec4 OverlayColor = OverlayColors[CurrentState];
			
			FinalColor.rgb = mix(FinalColor.rgb, OverlayColor.rgb, OverlayColor.a);
			
			// --- Piece Sprite ---
			int PieceId = PiecePosistions[ArrayIndex];
			
		if (PieceId >= 0) {
			// Tile is Occupied
			
			vec2 SpriteUv = vec2(LocalUv.x, 
			(LocalUv.y + 
			(1. + PieceOffsets[ArrayIndex]) // Vertical Default offset + Hover offset (max 2)
			 / 32.) // Divided by Vert Pixels in the Tile
			 * 0.5 // Times 0.5 to cut out a Tile sized area of the Piece, cuz 1 Piece Sprite is 2 Tiles Large
			 + 0.5); // Plus 0.5 to Display the bottom half of the Piece
			
			vec4 PieceColor = GetSprite(PieceId, SpriteUv);
			FinalColor.rgb = mix(FinalColor.rgb, PieceColor.rgb, PieceColor.a);
			}
		}
		
		// --- Below Piece Sprite ---
		
		if (GridPos.y < 7.0) {
			int BelowArrayIndex = ArrayIndex + 8;
			int BelowPieceId = PiecePosistions[BelowArrayIndex];
			
			if (BelowPieceId >= 0) {
				vec2 BelowSpriteUv = vec2(LocalUv.x, (LocalUv.y + (1. + PieceOffsets[BelowArrayIndex]) / 32.) * 0.5);
				
				vec4 PieceColor = GetSprite(BelowPieceId, BelowSpriteUv);
				FinalColor.rgb = mix(FinalColor.rgb, PieceColor.rgb, PieceColor.a);
			}
		}
	}
	
	COLOR = FinalColor;
}

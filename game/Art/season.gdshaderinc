// The time of year. CityView.Seasons.cs fills these for the climate of each city.
uniform float snow : hint_range(0,1);      // how much of the ground is under snow
uniform float snow_line=200.;              // snow lies all year above this height
uniform float dry_season;                  // added to the dryness of the country
uniform float rain : hint_range(0,1);
uniform vec3 turf_tone=vec3(1.);           // colour of living grass against its summer green

// Depth of cover at a place before slope and shelter are taken into account.
float snow_cover(vec3 at){
    float peaks=snow_line<150.?smoothstep(-4.5,3.5,at.y-snow_line+9.*(fractal(at.xz*.09+19.)-.5)):0.;
    return max(snow,peaks*.96);
}
// Thin snow breaks up along the folds of the ground, deep snow closes over them.
float snow_patches(float cover,float folds){
    float edge=1.-cover;
    return smoothstep(edge-.16,edge+.16,smoothstep(.24,.72,folds))*smoothstep(0.,.05,cover);
}

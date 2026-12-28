using Sim.Core;
using Sim.Politics;

namespace Victoria.UI;

/// English wording for political decisions. The simulation keeps its own texts for the log;
/// anything without an entry here falls back to them.
public static class PromptWords
{
    private static readonly (string Id, string Text)[] Levy =
    [
        ("pay", "Pay from the treasury"), ("delay", "Put it off (the next levy grows)"),
    ];

    /// city:event → text and its options.
    private static readonly Dictionary<string, (string Text, (string Id, string Text)[] Options)> Wars = new()
    {
        ["izmir:levy"] = ("The fleet levy: Istanbul asks for the price of oarsmen and a galley.",
            [.. Levy, ("spread", "Spread it over the quarters"), ("negotiate", "Bargain with the Kapudan Pasha (half the levy)"),
             ("crew", "Send the levents to the oars"), ("elders", "Share it fairly with the elders")]),
        ["izmir:ragusa"] = ("Ragusan merchants offer to carry Venetian goods under a neutral flag.",
            [("accept", "Accept"), ("decline", "No trade with the enemy, even at second hand"), ("toll", "Allow it, but tax neutral goods (+200 akçe)")]),
        ["izmir:french"] = ("The French consul asks for precedence at the quay.",
            [("grant", "Grant precedence"), ("refuse", "Refuse"), ("terms", "Limited precedence under the capitulations")]),
        ["izmir:dardanelles"] = ("The Venetian fleet has closed the Dardanelles. Istanbul asks Izmir for grain.",
            [("send", "Send the grain"), ("refuse", "Feed the city first"), ("fetva", "Obtain a fetva and share the grain fairly"),
             ("convoy", "Send it with an armed convoy")]),

        ["venice:levy"] = ("The Senate asks for the price of galleys and oarsmen.",
            [.. Levy, ("spread", "Spread it over the sestieri"), ("negotiate", "Bargain with the provveditore (half the levy)"),
             ("crew", "Send the Dalmatian crews to the oars"), ("elders", "Share it fairly with the scuole")]),
        ["venice:neutral"] = ("English and Ragusan ships offer to carry Ottoman goods.",
            [("accept", "Accept"), ("decline", "No trade with the enemy, even at second hand"), ("toll", "Allow it, but tax neutral goods (+200)")]),
        ["venice:dardanelles"] = ("The fleet will close the Dardanelles. It needs grain and crews from the lagoon.",
            [("send", "Give the fleet the grain"), ("refuse", "Feed the city first"), ("fetva", "Have the Patriarch appeal, and share the grain fairly"),
             ("convoy", "Send it with an armed convoy")]),
        ["venice:candia"] = ("Candia is about to fall. Morosini asks on what terms to surrender.",
            [("terms", "Approve an honourable surrender"), ("resist", "Send the last galleys"), ("treaty", "Ask for peace with trade clauses")]),

        ["amsterdam:levy"] = ("The Admiralty asks for the price of convoys and warships.",
            [.. Levy, ("spread", "Spread it over quarters and guilds"), ("negotiate", "Bargain with the States (half the levy)"),
             ("crew", "Attach the privateers to the fleet"), ("elders", "Share it fairly with the wardens")]),
        ["amsterdam:navigation"] = ("England has passed the Navigation Act: Dutch ships are shut out of English ports.",
            [("comply", "Accept it and turn to other ports"), ("retaliate", "Tax English goods in return"), ("terms", "Ask for an exception through the embassy")]),
        ["amsterdam:rampjaar"] = ("The French army is at the border. Opening the dykes would put the land under water.",
            [("flood", "Open the dykes"), ("refuse", "Spare the land"), ("fetva", "Calm the people through the preachers, flood a little"),
             ("convoy", "Raise companies of volunteers")]),
        ["amsterdam:dewitt"] = ("The brothers De Witt are in the hands of an angry crowd. The regents ask for protection.",
            [("protect", "Send the schutterij to protect the regents"), ("stand_aside", "Stand with the Prince"), ("elders", "Talk to both sides and disperse the crowd")]),

        ["london:levy"] = ("The city is asked to pay for the fleet and the army.",
            [.. Levy, ("spread", "Spread it over the wards and companies"), ("negotiate", "Bargain with Westminster (half the levy)"),
             ("crew", "Press the Thames watermen into the fleet"), ("elders", "Share it fairly with the wards' elders")]),
        ["london:dunkirk"] = ("Dunkirk privateers are taking the coal and corn ships at the mouth of the river.",
            [("convoy", "Bring the ships in under guard"), ("wait", "Hold them back until the danger has passed"), ("letters", "Give the merchants letters of marque (+200)")]),
        ["london:sides"] = ("The King has left the city. King and Parliament both claim the militia of London.",
            [("parliament", "Give the militia to Parliament"), ("king", "Stay loyal to the King"), ("fetva", "Have the preachers call for peace, and hold the walls for the city")]),
        ["london:medway"] = ("The Dutch fleet is in the Medway. No coal comes up the river and the city is afraid.",
            [("chain", "Sink ships and block the river"), ("guns", "Send guns and volunteers to Woolwich"), ("treaty", "Press for the peace talks at Breda")]),
        ["london:orange"] = ("King James has fled and the Prince of Orange is nearing the city.",
            [("welcome", "Go out with the aldermen to welcome the Prince"), ("shut", "Shut the gates and wait"), ("terms", "Ask his word for the city's charter")]),
        ["lisbon:levy"] = ("The city is asked to pay for the fleet and the army.",
            [.. Levy, ("spread", "Spread it over the banners and the merchants"), ("negotiate", "Bargain with the palace (half the levy)"),
             ("crew", "Press the boatmen of the Tagus into the fleet"), ("elders", "Share it fairly with the Judge of the People")]),
        ["lisbon:blockade"] = ("A Dutch fleet is cruising off the coast, waiting for the ships of Lisbon.",
            [("hold", "Keep the carracks in port"), ("escort", "Open the way with galleons"), ("night", "Slip the small caravels out by night")]),
        ["lisbon:bahia"] = ("The Dutch have taken Bahia. The sugar has stopped, and a fleet is fitting out in Lisbon.",
            [("join", "Fit out a galleon in the city's name"), ("prayers", "Order prayers and processions"), ("lend", "Lend the fleet money at interest (+200)")]),
        ["lisbon:acclaim"] = ("Forty nobles have stormed the Ribeira palace. The Duke of Braganza is being proclaimed King John IV.",
            [("acclaim", "Proclaim the new king under the banner of the Council"), ("vicereine", "Stand by the vicereine Margaret"), ("fetva", "Open the gates and let the clergy keep the square quiet")]),
        ["lisbon:blake"] = ("Prince Rupert has taken refuge in the harbour. Admiral Blake lies off the river, waiting for the Brazil fleet.",
            [("shelter", "Protect Rupert"), ("expel", "Ask Rupert to leave"), ("treaty", "Open talks with London")]),

        ["seville:levy"] = ("The king asks the city to pay for his armies and the fleet.",
            [.. Levy, ("spread", "Spread it over the parishes and the merchants"), ("negotiate", "Bargain with the Asistente (half the levy)"),
             ("crew", "Press the seamen of Triana into the galleons"), ("elders", "Share it fairly with the jurados")]),
        ["seville:matanzas"] = ("Piet Hein has taken the silver fleet of New Spain in the bay of Matanzas. Nobody at the Consulado will lend to anybody.",
            [("calm", "Extend the bills that fall due"), ("lend", "Lend the Consulado money from the city chest"), ("guard", "Fit out two more galleons for the next fleet")]),
        ["seville:seizure"] = ("The fleet is home, but the king is taking the merchants' silver. They will be paid in annuities.",
            [("accept", "Carry out the order"), ("indulto", "Offer the crown a common gift instead"), ("blind", "Do not see the unregistered silver")]),
        ["seville:stayner"] = ("The English have burned the galleons of Tierra Firme off Cádiz. Blake holds the mouth of the river.",
            [("hold", "Keep the ships inside the bar of Sanlúcar"), ("neutral", "Send the goods under the flag of Hamburg"), ("treaty", "Talk quietly with the merchants of London")]),

        ["paris:levy"] = ("The king asks the city to pay for his army.",
            [.. Levy, ("spread", "Spread it over the quarters and the merchants"), ("negotiate", "Remonstrate together with the Parlement (half the levy)"),
             ("crew", "Send the boatmen to the army's supply barges"), ("elders", "Share it fairly with the captains of the quarters")]),
        ["paris:corbie"] = ("The Spaniards are over the Somme and Corbie has fallen. The rich are loading their coaches, and the guilds ask the king for muskets.",
            [("calm", "Hold the gates and let nobody leave"), ("arm", "Raise a regiment from the guilds"), ("horses", "Ask every coach for one horse")]),
        ["paris:siege"] = ("The court fled to Saint-Germain in the night. Condé's soldiers have cut the bread roads, and the Seine is full of ice.",
            [("hold", "Hold out with the Parlement"), ("bread", "Send guards by night to the bakers of Gonesse"), ("treaty", "Talk quietly with the court")]),
        ["paris:capitation"] = ("The king wants a poll tax from everybody: twenty-two classes, from the Dauphin to the day labourer.",
            [("accept", "Draw up the lists, quarter by quarter"), ("lump", "Let the guilds pay one sum"), ("blind", "Leave the poor off the lists")]),

        ["timbuktu:levy"] = ("An order has gone out for the forts along the river and for the campaign: the city is to give millet, boats and gold.",
            [.. Levy, ("spread", "Spread it over the villages and the market"), ("negotiate", "Write to Djenné and ask for half of it there (half the levy)"),
             ("crew", "Lend the boats of Kabara to the campaign"), ("elders", "Share it fairly with the village elders")]),
        ["timbuktu:kervan"] = ("The year's caravan for Marrakesh is being loaded. The order says gold, ivory and captives. The captives are from the war with Mali. They sit in the courtyard, tied to one rope, and one of them is reciting the Quran aloud.",
            [("gold", "Let them go and send gold instead (600)"), ("qadi", "The qadi hears them one by one, and whoever is free goes home"), ("send", "An order is an order. The caravan leaves"), ("letter", "Write to the sultan yourself: a debt is paid in gold, not in people")]),
        ["timbuktu:mansur"] = ("The messenger from the desert spoke before he was off his horse: Sultan Ahmad al-Mansur is dead of the plague. Marrakesh has sworn allegiance to one son and Fez to another. Whose name will be read out on Friday? The soldiers are asking who will pay them.",
            [("zidan", "Have Zidan's name read"), ("faris", "Have the name of Abu Faris in Marrakesh read"), ("nameless", "Let the imam say 'our sultan' and no name"), ("wages", "Pay the soldiers before the sermon (600)"), ("both", "Send both brothers the same letter and the same gift")]),
        ["timbuktu:tilimsani"] = ("The soldiers have led Pasha Mahmud Longo down from the kasbah and put their own commander, Ali al-Tilimsani, in his place. Nobody asked the sultan. The new pasha has sent for you: are you with him or against him?",
            [("oath", "Say that you are with him, and shake his hand"), ("work", "Say that you belong to the city, and go back to your work"), ("old", "Open your house to Mahmud Longo, and let nobody touch him"), ("terms", "Name your terms: no soldier in the market, and wages on the day they are due")]),
        ["timbuktu:veda"] = ("Zidan's envoy has come. The sultan wants to know about this country: how many soldiers are left, and how many mithqals of gold come in? The envoy read the register, laughed and closed it. 'My master will send no more pashas,' he said. 'Govern yourselves.'",
            [("gift", "See the envoy off with a gift and keep the name in the sermon (300)"), ("feast", "Have the drums beaten for three days"), ("officers", "Ask at least for officers and powder"), ("council", "Seat qadi, merchant, soldier and villager at one table")]),
        ["timbuktu:gao"] = ("Pasha Abd al-Qadir wanted every fort in his own hand, and the soldiers at Gao have risen. They are coming up the river by boat. Two armies stand at the gate, and both of them are Arma.",
            [("shut", "Shut the gates to both"), ("pasha", "Stand by the pasha"), ("gao_men", "Open the gate to the men of Gao"), ("between", "Walk out between the two armies with the qadi")]),
        ["timbuktu:hutbe"] = ("The last Saadian sultan has been killed in Marrakesh. For seventy years the name of his house was read out here every Friday. The imam is standing before the pulpit and looking at you.",
            [("pasha", "Let the pasha's name be read"), ("faithful", "Say 'the commander of the faithful' and let everybody think of whom they like"), ("silence", "Let no name be read this Friday"), ("poor", "Let the name of the city be read, and give out bread afterwards (400)"), ("prayer", "Climb the pulpit yourself and pray for rain and peace")]),
        ["timbuktu:resid"] = ("The new sultan, Moulay al-Rashid, has chased an enemy with his soldiers to the edge of the desert. His commander wants an oath. The pasha has been in office for three months, and the one before him lasted two.",
            [("words", "Swear the oath, but promise no tax"), ("water", "Give his horses water and his soldiers millet (400)"), ("wall", "Have the guns hauled up to the kasbah"), ("scholar", "Receive him with a scholar and let them talk until morning")]),

        ["isfahan:levy"] = ("The Shah asks for men and provisions for the campaign.",
            [.. Levy, ("spread", "Spread it over quarters and guilds"), ("negotiate", "Bargain with the vizier (half the levy)"),
             ("crew", "Send the tribal horsemen"), ("elders", "Share it fairly with the kadkhudas")]),
        ["isfahan:embargo"] = ("The Ottoman border is closed to the silk caravans.",
            [("gulf", "Turn the silk to the Gulf"), ("wait", "Hold the caravans"), ("toll", "Bribe the border lords to let it pass (+200)")]),
        ["isfahan:baghdad"] = ("The Ottoman army is besieging Baghdad. The city must send grain.",
            [("send", "Send the grain"), ("refuse", "Feed the city first"), ("fetva", "Obtain a ruling and share the grain fairly"),
             ("convoy", "Send it with an armed caravan")]),
        ["isfahan:zuhab"] = ("Peace at Zuhab: the border and the caravans are on the table.",
            [("accept", "Accept the peace as it stands"), ("resist", "Urge the Shah to hold out for Baghdad"), ("treaty", "Ask for safe passage for caravans")]),

        ["agra:levy"] = ("The emperor's army is taking the field. The camp asks the city for money, oxen and provisions.",
            [.. Levy, ("spread", "Spread it over the quarters and the mahajans"), ("negotiate", "Bargain with the diwan (half the levy)"),
             ("crew", "Lend the river boats for the army's bridge"), ("elders", "Share it fairly with the headmen of the quarters")]),
        ["agra:siege"] = ("Aurangzeb has won at Samugarh and entered the city. The old emperor has shut the gates of the fort. The river gate is taken, and there is no water left to drink inside.",
            [("count", "Guard the bazaars and take no side"), ("water", "Send water into the fort by night"), ("keys", "Bring Aurangzeb the keys of the city")]),
        ["agra:jizya"] = ("The emperor asks a poll tax again from all who are not Muslims. A crowd is gathering before the fort.",
            [("accept", "Open the registers and collect the tax"), ("lump", "Let the mahajans pay one sum"), ("blind", "Leave the poor off the registers")]),
        ["agra:sikandra"] = ("Rajaram's Jats came down on Sikandra in the night. They are plundering Akbar's tomb, and the guards are too few.",
            [("walls", "Hold the city and stay in the fort"), ("ride", "Ride after them with the horsemen at hand"), ("talk", "Call the headmen of the villages to talks")]),

        ["beijing:levy"] = ("The Ministry of War is sending an army to the frontier. It asks the city for silver, carts and grain.",
            [.. Levy, ("spread", "Spread it over the shops and the merchants' halls"), ("negotiate", "Bargain with the ministry (half the levy)"),
             ("crew", "Lend the canal boats to the army"), ("elders", "Share it fairly with the heads of the wards")]),
        ["beijing:raid"] = ("Manchu horsemen have broken through the Great Wall. Hong Taiji stands before the city. Yuan Chonghuan made the march in two nights, and his men are fighting outside the Guangqu Gate.",
            [("walls", "Shut the gates and man the walls"), ("refuge", "Let the villagers in first (400)"), ("bread", "Send bread and arrows to the men outside")]),
        ["beijing:fall"] = ("Li Zicheng stands before the walls with hundreds of thousands. The soldiers have had no pay for months. Word has come that one of the gates will be opened from inside.",
            [("hold", "Hold the wall as long as there are men"), ("granary", "Open the granaries and guard the markets"), ("keys", "Give up the keys for a promise not to plunder")]),
        ["beijing:move"] = ("The new dynasty has set the inner city aside for its own soldiers. Every Chinese household must move to the outer city in the south. Four taels will be paid for each room.",
            [("obey", "Carry out the order and pay out room by room"), ("time", "Ask for time until the winter is over"), ("carts", "Give carts and storerooms to those who move (500)"),
             ("lanes", "Find room in the outer city and move street by street")]),

        ["mexico:levy"] = ("The king wants money: for the forts of Manila, for the guards on the coast, for the fleet. The city is to give silver, flour and men.",
            [.. Levy, ("spread", "Spread it over the wards and the two Indian republics"), ("negotiate", "Bargain with the Consulado (half the levy)"),
             ("crew", "Send a company of volunteers to the coast"), ("elders", "Share it fairly with the governors of the two republics")]),
        ["mexico:gua"] = ("The August rains have carried the lake into the streets. People go past San Francisco by canoe, and at night the adobe houses fall in. The viceroy wants the dykes and causeways mended. A steward has worked out what it would cost to drain the lake: 468,487 pesos and fifteen thousand men.",
            [("dikes", "Mend the dykes and the stone causeways"), ("wages", "Mend them, but pay every man a daily wage (500)"), ("houses", "Timber and bread for the Indian quarters first"), ("friar", "Give the work to Friar Torquemada, who speaks everybody's language")]),
        ["mexico:tunel"] = ("The water has come back. Enrico Martínez, printer, clockmaker and cosmographer, will drive a tunnel under the mountain at Huehuetoca, so that the lakes can run off to the sea. Four thousand five hundred Indians have been called up. At the bottom of the shafts the earth runs like water, and every week they bring up the dead.",
            [("draft", "Keep calling men up and be done before the rains"), ("hospital", "A hospital and wages at the shafts (600)"), ("lining", "Slow down and line the tunnel with stone"), ("shaft", "Go down a shaft yourself and talk with the foremen")]),
        ["mexico:paskalya"] = ("Holy Week. The viceroy is dead and the judges rule the city. Everybody whispers the same thing: the Blacks are going to rise. Yet last winter fifteen hundred of them did no more than carry a coffin through the streets with empty hands. In it lay a woman whose owner had beaten her to death. Now processions are forbidden and the churches are shut, and the judges have arrested the elders of the brotherhoods.",
            [("proof", "Ask the judges for proof, not for gossip"), ("owner", "Put the woman's owner on trial"), ("watch", "Send out patrols and keep the prisoners inside"), ("gallows", "Let the gallows go up in the square"), ("walk", "Allow the procession and walk with the brotherhoods")]),
        ["mexico:spilbergen"] = ("Five Dutch ships have come into the bay of Acapulco. Admiral Joris van Spilbergen flies a white flag. He will give up his prisoners and wants meat, lemons and water for them. There are few guns on the shore, and the Manila galleon may come in sight any day.",
            [("trade", "Make the exchange: food for the prisoners"), ("fires", "Light fires along the coast to warn the galleon (300)"), ("levy_road", "Send a company down to Acapulco"), ("fort", "Have the engineer Adrian Boot draw a fort")]),
        ["mexico:tumulto"] = ("The viceroy Gelves is after the hoarders of maize, and Archbishop Pérez de la Serna is after the viceroy. The archbishop put the whole city under an interdict, and the viceroy had him set on a mule and sent into exile. This morning the square is full. 'Long live Christ! Death to bad government!' The palace gate is on fire.",
            [("bell", "Open the convents and take in the wounded"), ("viceroy", "Get the viceroy out by the back door to San Francisco"), ("bishop", "Have the archbishop called back"), ("maize", "Open the granary and sell maize at the old price (600)"), ("talk", "Step out on the palace balcony and speak to the crowd")]),
        ["mexico:sel"] = ("On the night of Saint Matthew it rained for thirty-six hours, and the city is a lake now. Mass is said on the rooftops, neighbours visit each other by canoe, and the adobe quarters have melted away. Nobody knows when the water will go. One sentence is already making the rounds: let us move the city to dry land.",
            [("planks", "Plank bridges from house to house and a landing in the square"), ("bread", "Bread by canoe for the families on the roofs (700)"), ("move", "Talk about moving the city to Tacubaya"), ("dykes", "Build the old dyke again as the Indian masters built it")]),
        ["mexico:lorencillo"] = ("A rider from Veracruz: pirates deceived the watch with two Spanish ships and landed at night. They are led by Laurens de Graaf, whom people call Lorencillo, and by Van Hoorn. They have locked the whole town into the church. They are loading free Blacks and mulattos into their ships to sell them as slaves.",
            [("ransom", "Send money for the ransom of the hostages (600)"), ("march", "Raise a regiment from the guilds and march to the coast"), ("wait", "Block the road and let nobody leave the city"), ("names", "Write down the name of everybody who was taken, and have them looked for in Santo Domingo")]),
        ["mexico:misir"] = ("Last year the wheat and the maize rotted in the water. Today a woman was crushed in front of the granary. The crowd took her on their shoulders and carried her to the archbishop, and then to the palace. Nobody opened. Now stones are flying, the stalls in the square have caught fire, and smoke is coming out of the city's archive.",
            [("archive", "Run to help Sigüenza and save the registers through the window"), ("maize", "Buy up the maize of all the provinces and give it out (800)"), ("volley", "Let the guard fire"), ("banish", "Drive the Indians out of the middle of the city"), ("door", "Open the door and carry the woman yourself")]),

        ["manila:levy"] = ("An order has come for the forts of Ternate and for the fleet: the city is to give rice, rowers and silver.",
            [.. Levy, ("spread", "Spread it over the villages and the Parián"), ("negotiate", "Write to Mexico and ask for half of it there (half the levy)"),
             ("crew", "Lend the coasting boats to the fleet"), ("elders", "Share it fairly with the chiefs and the Chinese captain")]),
        ["manila:noort"] = ("Two Dutch ships have anchored at the mouth of the bay and rob the junks as they come in. There is no warship in the harbour. The judge Antonio de Morga has had fourteen guns carried from the fort to the San Diego, a merchantman, and wants to put to sea.",
            [("sail", "Sail today, before the Dutch are gone"), ("ballast", "Unload her first, take in ballast and try the guns (300)"), ("stay", "Nobody sails. Send word to the junks"), ("board", "Row out by night and board them")]),
        ["manila:parian"] = ("For months everybody has said the same thing: the Chinese will rise. The Chinese have heard a thing too: the Spaniards will kill us all. Tonight fires are burning on the far side of the river, and in the Parián they are sharpening knives.",
            [("word", "Go to the Parián alone and give them your word"), ("inside", "Open the gates and take in every Chinese who asks (400)"), ("guns", "Shut the gates and turn the guns on the Parián"), ("captain", "Send Juan Bautista de Vera, the captain of the Chinese")]),
        ["manila:wittert"] = ("Admiral Wittert has lain at the mouth of the bay for five months. He has taken twenty-three merchant ships, and the silk of the junks is going into his own hold. At Cavite the galleons are being made ready, but they have too few guns.",
            [("foundry", "Give the foundry copper and master founders (500)"), ("bells", "Ask the churches for their bells"), ("lights", "Light fires on the shore and turn the junks to another harbour"), ("dawn", "Fall on him at dawn, before he can weigh anchor")]),
        ["manila:calamba"] = ("The Chinese who were forced to settle in the rice fields of Calamba have risen. Three hundred of them had died of fever this summer. The crowd is marching along the lake towards the city, and in the Parián every door is bolted.",
            [("rents", "Cancel the rents and let whoever wants to go back to the Parián"), ("road", "Hold the road at San Pedro Makati and keep them from the city"), ("order", "Punish every Chinese in the city"), ("envoy", "Go to the lake with a Dominican and a Chinese merchant")]),
        ["manila:naval"] = ("Eighteen Dutch ships are on their way. The whole fleet is two old galleons, the Encarnación and the Rosario. Their planks are rotten and their guns must come out of the fort. The city still lies in the rubble of last winter's earthquake.",
            [("vow", "Make a vow to Our Lady of the Rosary together with the crews"), ("timber", "Give the galleons the beams of the houses (500)"), ("river", "Haul the galleons into the river and wait behind their guns"), ("strait", "Wait for them in the narrows of San Bernardino")]),
        ["manila:kosinga"] = ("Koxinga has taken the Dutch fort on Formosa. An Italian friar in the robes of a mandarin, Vittorio Riccio, has brought his letter: tribute or war. The garrisons of Ternate and Zamboanga have been called home. A crowd is gathering in the Parián, and the gunners have lit their matches.",
            [("priest", "Hold your fire and send the friar to the crowd"), ("ships", "Give ships and rice to the Chinese who want to leave (500)"), ("register", "Everybody is to register and then stay at home"), ("fire", "Let the gunners fire"), ("answer", "Write the answer yourself and send it back with the friar")]),
        ["malacca:levy"] = ("An order has come from Goa: the city is to give ships, powder and silver for the fleet.",
            [.. Levy, ("spread", "Spread it over the quarters and the merchants"), ("negotiate", "Bargain with the viceroy (half the levy)"),
             ("crew", "Lend the junks to the fleet"), ("elders", "Share it fairly with the headmen of the quarters")]),
        ["malacca:catarina"] = ("The Santa Catarina, on her way from Macau, has been taken by the Dutch in the mouth of the Johor river. Twelve hundred bales of raw silk are gone, and all the porcelain. Seven hundred people from her decks stand on the shore and wait for boats from Malacca.",
            [("people", "Send boats and bread for the people (400)"), ("johor", "Burn the villages on the coast of Johor"), ("convoy", "From now on, meet the ship of Macau with a warship"), ("letter", "Write to the Dutch admiral and ask for the prisoners")]),
        ["malacca:siege"] = ("Matelief's eleven ships have dropped anchor, and the boats of Johor hold the river. The suburbs are burning. Inside the walls there are a hundred and eighty people who can hold a weapon, some of them Japanese.",
            [("open", "Open the gates and let the people of the quarters in"), ("shut", "Shut the gates and keep the rice for the soldiers"), ("free", "Promise freedom to every slave who takes up arms"), ("sortie", "Storm their guns by night")]),
        ["malacca:relief"] = ("The great fleet of Goa has come up over the horizon, and the Dutch have raised the siege. They fought at sea for two days. Now three thousand hungry men lie on the quay, half of them wounded.",
            [("feed", "Feed the men and open the hospitals (500)"), ("houses", "Quarter them in the houses"), ("away", "Send the fleet back to Goa as soon as you can"), ("guards", "Ask the viceroy to leave two galleys here")]),
        ["malacca:aceh"] = ("The fleet of the Sultan of Aceh fills the strait: more than two hundred sails, and guns the size of elephants. Twenty thousand men are digging trenches on Bukit China. The Franciscan convent is in their hands.",
            [("river", "Trap their fleet in the mouth of the river"), ("burn", "Burn the suburbs so that they find no cover"), ("rice", "Open the store and give the quarters rice (400)"), ("johor", "Ask Johor and Pahang for help")]),
        ["malacca:voc"] = ("Twelve ships of the Dutch Company have closed the harbour, and forty boats of Johor have joined them. The bastion of São Domingos is being shot to pieces. There is hunger in the city, and fever and plague come behind it.",
            [("ration", "Count the rice and give everybody the same share"), ("boats", "Send the women and children to Makassar (500)"), ("walls", "Stay on the wall to the last man"), ("terms", "Sit down with the Company and talk about a ransom")]),
        ["osaka:levy"] = ("An order has come down from the castle: the city is to give silver and men for soldiers, stone and loads of rice.",
            [.. Levy, ("spread", "Spread it over the streets and the merchants"), ("negotiate", "Bargain with the castle (half the levy)"),
             ("crew", "Lend the rice ships to the army"), ("elders", "Share it fairly with the heads of the streets")]),
        ["osaka:sekigahara"] = ("At Sekigahara they fought until noon, and the army of the west has broken. Mori Terumoto sits in the castle with thirty thousand men. Tokugawa Ieyasu is marching on the city.",
            [("calm", "Open the shops and take armed men off the streets"), ("feed", "Feed the fleeing soldiers and take their weapons (400)"), ("letter", "Speak with Terumoto so that he leaves without a fight")]),
        ["osaka:siege"] = ("Two hundred thousand of the Tokugawa's men have pitched their camps round the city. Masterless samurai have poured into the castle by the ten thousand. The guns fire day and night.",
            [("gates", "Defend the city together with the castle"), ("boats", "Send the women and children up the river by boat"), ("rice", "Empty the storehouses and give out the rice (500)"), ("truce", "Send go-betweens to the peace table")]),
        ["osaka:fall"] = ("The outer moats were filled in and the castle stood bare. On a summer's day the great keep burned. The people take up their bundles and run north, to the bridges.",
            [("bridges", "Hold the bridges open and let everybody cross"), ("fire", "Pull down the streets in the path of the fire"), ("terms", "Go to the victors and have the plundering stopped")]),
        ["osaka:fushimi"] = ("The shogun has made Osaka his own city and is emptying Fushimi. Its shopkeepers are to move here, street by street. The burnt quarters are waiting for new owners.",
            [("lots", "Divide the burnt lots evenly, free of tax"), ("sell", "Sell the lots to whoever pays most"), ("timber", "Give timber and tiles to those who come (500)"),
             ("streets", "Move every street together with its neighbours")]),

        ["surat:levy"] = ("The Mughal governor asks for the price of walls and soldiers.",
            [.. Levy, ("spread", "Spread it over quarters and merchants"), ("negotiate", "Bargain with the subahdar (half the levy)"),
             ("crew", "Post the port crews on the walls"), ("elders", "Share it fairly with the mahajan")]),
        ["surat:shivaji"] = ("Shivaji's horsemen are at the gates and demand tribute.",
            [("chauth", "Pay the tribute"), ("resist", "Withdraw to the castle and defend the city"), ("toll", "Bargain with the bankers' bills (+200)")]),
        ["surat:child"] = ("Company ships are stopping pilgrim and merchant ships.",
            [("seize", "Seize the goods in the factory"), ("yield", "Give in to the blockade"), ("fetva", "Obtain a fetva and put the pilgrims first"),
             ("convoy", "Give the pilgrim ships an armed convoy")]),
        ["surat:gunsway"] = ("The robbery of the Gunsway: the Mughal court blames the Europeans.",
            [("demand", "Demand damages from the factories"), ("close", "Close the factories"), ("treaty", "Settle in return for convoys")]),
    };

    private static readonly Dictionary<string, string> WarNames = new()
    {
        ["izmir"] = "The Cretan War", ["venice"] = "The wars of Candia and the Morea", ["amsterdam"] = "The English wars", ["london"] = "The wars of the realm", ["lisbon"] = "The wars of the crown and the sea", ["seville"] = "The wars of Spain", ["paris"] = "The wars of France",
        ["isfahan"] = "The Ottoman–Safavid war", ["surat"] = "Maratha raids and the Company's war", ["agra"] = "The wars of the Mughals", ["beijing"] = "The wars on the frontier", ["osaka"] = "The wars of the realm", ["malacca"] = "The wars for the strait", ["manila"] = "The wars of the islands", ["timbuktu"] = "The wars of the sand and the river", ["mexico"] = "The troubles of the lake and the realm",
    };

    /// chain:stage → title, text and its options.
    private static readonly Dictionary<string, (string Title, string Text, (string Id, string Text)[] Options)> Chains = new()
    {
        ["consuls:house"] = ("The consuls move to Izmir", "The Dutch consul wants to move from Chios to Izmir and asks for a house beside the customs house.",
            [("grant", "Give him the house (200 akçe)"), ("refer", "Refer it to Istanbul")]),
        ["consuls:bailo"] = ("The consuls move to Izmir", "The Venetian bailo complains of the favour shown to the Dutch.",
            [("venice", "Favour Venice"), ("gifts", "Send gifts to both (300 akçe)"), ("silent", "Do not answer")]),
        ["holy_league:levy"] = ("Vienna and the Holy League", "A campaign levy is demanded for the march on Vienna: 1,200 akçe.",
            [("treasury", "Pay from the treasury"), ("estates", "Lay it on the estates")]),
        ["holy_league:league"] = ("Vienna and the Holy League", "Venice has joined the Holy League. Venetian ships are in the harbour.",
            [("cut", "Cut trade with Venice"), ("quiet", "Let it go on quietly")]),
        ["kalenderoglu:gate"] = ("Kalenderoğlu at the gates", "The rebel horsemen of Kalenderoğlu are riding for Bursa. Most of its quarters lie outside the walls.",
            [("castle", "Bring the people into the castle and leave the outer quarters"), ("street", "Hold every street with the guilds (400)"), ("ransom", "Pay them to ride on (900)")]),
        ["kalenderoglu:ash"] = ("Kalenderoğlu at the gates", "The riders are gone. The quarter of Emir Sultan is ash, and the silk shops are empty.",
            [("rebuild", "Rebuild it from the treasury (600)"), ("share", "Lay the bill on the merchants and the vakıfs"), ("leave", "Let everybody build his own house")]),
        ["atmeydani:square"] = ("The horsemen in the square", "The cavalry of the Porte has gathered in the old racecourse. They want the heads of the pashas who lost to the rebels, and of the favourites in the palace.",
            [("mufti", "Send the mufti to speak with them"), ("purse", "Pay their late wages out of the city's chest"), ("shut", "Shut the bazaar and wait")]),
        ["atmeydani:hans"] = ("The horsemen in the square", "The janissaries have sided with the grand vizier. The horsemen have withdrawn into the merchants' inns and hold the doors.",
            [("fire", "Have the guns drawn up before the inns"), ("terms", "Promise safety to all who leave"), ("aside", "Let the two corps settle it between them")]),
        ["resello:stamp"] = ("Twice the value", "The king has ordered that copper coins be stamped and pass at twice their value. Everybody is to bring theirs to the mint within thirty days.",
            [("carts", "Send the city's carts round to collect it"), ("wait", "Let the shops go on at the old value"), ("force", "Carry out the decree to the letter")]),
        ["resello:silver"] = ("Twice the value", "The silver has gone into hiding. The merchants pay in copper and ask to be paid in silver.",
            [("rate", "Order that copper be taken for silver at par"), ("premium", "Let the market set the price of silver"), ("bread", "Let the city pay the difference on bread")]),
        ["sebastiao:letters"] = ("The hidden king", "A man in Venice says that he is King Sebastian, who did not die in Morocco but did penance for twenty years. His letters go from hand to hand in Lisbon.",
            [("burn", "Burn the letters on the Rossio"), ("envoy", "Send somebody who knew his face"), ("listen", "Let them read")]),
        ["sebastiao:friar"] = ("The hidden king", "The man is in Spanish hands. The friar who wrote for him is hiding in Alfama, and the court wants him.",
            [("give", "Give them the friar"), ("boat", "Put him on a caravel at night"), ("cloister", "Stand in the door of the convent")]),
        ["essex:ride"] = ("The Earl of Essex rides in", "The Earl has come into the city with two hundred swords, crying that the Queen has been sold. The people watch from their windows.",
            [("gates", "Shut the gates and hang the chains across the streets"), ("doors", "Let everybody stay at home"), ("dinner", "Ask the Earl to your table and hear him out")]),
        ["essex:names"] = ("The Earl of Essex rides in", "The Earl has lost his head in the Tower. The court asks who in the city had given him their word.",
            [("give", "Give them the names"), ("fine", "Settle it with a fine"), ("none", "Say that you saw nobody")]),
        ["covo:cloth"] = ("The journey of Rabbi Covo", "The officers of the janissaries find this year's cloth too thin. The weavers say that wool has become dear, and ask for less to be asked of them.",
            [("plead", "Send Rabbi Covo to Istanbul with a petition"), ("weave", "Make up the cloth from the treasury (700)"), ("press", "Order the looms to work by night as well")]),
        ["covo:answer"] = ("The journey of Rabbi Covo", "Hard news from Istanbul: the envoys themselves are to answer for the cloth.",
            [("save", "Put all your weight behind them"), ("silent", "Do not meddle with the judgement")]),
        ["tulba:levy"] = ("The soldiers' own tax", "Cavalrymen ride from village to village and take a tax that stands in no law. The peasants leave their fields and flee into the city.",
            [("ban", "Forbid it, and hang whoever collects it"), ("share", "Take half for the treasury and ask no more (+700)"), ("wink", "Look the other way")]),
        ["tulba:oath"] = ("The soldiers' own tax", "The cavalrymen have sworn an oath at the shrine of Tanta. They have chosen a sultan of their own and are marching on Cairo.",
            [("guns", "Meet them with the beys and the guns (800)"), ("sheikhs", "Send the sheikhs of al-Azhar to speak with them"), ("yield", "Give them what they want")]),
        ["interdetto:sarpi"] = ("The papal interdict", "Pope Paul V has excommunicated the Republic. The Senate waits for Paolo Sarpi's defence.",
            [("support", "Support Sarpi"), ("yield", "Seek an accord with the Pope")]),
        ["interdetto:jesuits"] = ("The papal interdict", "What is to become of the Jesuits who will not disobey the interdict?",
            [("expel", "Expel the Jesuits"), ("keep", "Let them stay")]),
        ["lega:join"] = ("The Holy League and the Morea", "The Emperor and the Pope call the Republic to the Holy League.",
            [("join", "Join the League"), ("neutral", "Stay neutral")]),
        ["lega:morosini"] = ("The Holy League and the Morea", "Morosini asks for galleys and money for the Morea.",
            [("fleet", "Give him the fleet (300)"), ("refuse", "The treasury cannot bear it")]),
        ["remonstrant:side"] = ("The Remonstrant quarrel", "The quarrel between Arminians and Gomarists has spilled into the streets.",
            [("remonstrant", "Shield the Remonstrants"), ("gomarist", "Stand with the Gomarists")]),
        ["remonstrant:oldenbarnevelt"] = ("The Remonstrant quarrel", "Oldenbarnevelt is on trial.",
            [("defend", "Petition in his favour"), ("silent", "Stay silent")]),
        ["tulpen:contracts"] = ("The tulip mania", "The tulip futures have collapsed. The buyers do not want to pay.",
            [("honour", "The contracts stand"), ("void", "Suspend the contracts")]),
        ["tulpen:settle"] = ("The tulip mania", "The courts propose to settle at three and a half per cent of the debt.",
            [("accept", "Settle at three and a half per cent"), ("courts", "Leave it to the courts")]),
        ["cockayne:dye"] = ("Cockayne's project", "Alderman Cockayne wants the export of undyed cloth forbidden, and the dyeing done in London.",
            [("support", "Support the project"), ("oppose", "Stand with the Merchant Adventurers")]),
        ["cockayne:ban"] = ("Cockayne's project", "The Dutch have shut their door to English cloth. The warehouses are filling up.",
            [("restore", "Call the old company back"), ("hold", "Hold out")]),
        ["yangin:houses"] = ("The Great Fire", "A fire from Pudding Lane is growing with the wind. Shall the houses in its way be pulled down?",
            [("pull", "Pull them down at once"), ("wait", "Wait for the owners' leave")]),
        ["yangin:plan"] = ("The Great Fire", "Christopher Wren has laid a plan of wide new streets before the city.",
            [("wren", "Carry out the new plan (500)"), ("lanes", "Rebuild the old streets in brick")]),
        ["af:plea"] = ("The general pardon", "The New Christians offer the king a great sum for a general pardon of the Inquisition's prisoners.",
            [("support", "Support their petition"), ("oppose", "Stand with the Holy Office")]),
        ["af:gates"] = ("The general pardon", "The pardon has been read. The dungeons of the Estaus palace are opening, and a crowd is gathering on the Rossio.",
            [("guard", "Guard them home with the companies"), ("leave", "Do not meddle with the crowd")]),
        ["morisko:edict"] = ("The Moriscos are driven out", "The edict has been read. The Moriscos, grandchildren of baptised Muslims, must leave the city within thirty days. Houses are being sold off in Triana and San Bernardo.",
            [("obey", "Carry out the edict to the letter"), ("time", "Ask for time for the old, the children and the craftsmen")]),
        ["morisko:ships"] = ("The Moriscos are driven out", "The ships are waiting at the Arenal. The exiles are told to pay for their own passage.",
            [("pay", "Let the city pay for the poor"), ("charge", "Let everyone pay their own way")]),
        ["rentes:review"] = ("The city's annuities", "Sully is going through the annuities that the king pays at the Hôtel de Ville, one by one. The old ones will be cut. Widows, clerks and shopkeepers are waiting at your door.",
            [("speak", "Speak for them before the king"), ("books", "Have the city go through the books as well"), ("obey", "Carry out the list as it stands")]),
        ["rentes:crowd"] = ("The city's annuities", "The quarters have gathered in front of the Hôtel de Ville to protect you. The king may take it for a rising.",
            [("home", "Speak from the window and send them home"), ("stand", "Leave the militia at the door"), ("pay", "Let the city pay the missing interest this year")]),
        ["fronde:broussel"] = ("The barricades", "The court has taken old Broussel of the Parlement from his house. Within an hour chains were across the streets, and there are more than twelve hundred barricades.",
            [("release", "Go to the palace and ask for Broussel"), ("militia", "Send the militia to clear the barricades"), ("count", "Let the militia guard the shops and leave the barricades alone")]),
        ["fronde:chains"] = ("The barricades", "Broussel is free. The chains still hang on the walls, and the quarters do not want to give them up.",
            [("leave", "Leave the chains with the quarters"), ("collect", "Lock the chains up in the Hôtel de Ville")]),
        ["kitlik:ovens"] = ("The hungry winter", "Two harvests in a row have rotted. People queue at the Halles before dawn, and every day hundreds more come in from the villages.",
            [("royal", "Build thirty ovens in the city's courtyards"), ("search", "Search the barns and have hidden grain sold"), ("gates", "Shut the gates to the poor from outside")]),
        ["kitlik:saint"] = ("The hungry winter", "The people want to carry the shrine of Saint Geneviève through the streets. This time they will not pray for rain but for bread.",
            [("walk", "Walk at the head of the procession"), ("alms", "Collect from door to door instead")]),
        ["saat:gate"] = ("The clock that strikes by itself", "A man from the far west has come up the canal. In his chest he has a clock that strikes by itself. The eunuch Ma Tang held him at Tianjin for months, and now the palace asks for the clock and not for the man.",
            [("send", "Send him to the palace with his clock"), ("rites", "Follow the rule: hand him to the Ministry of Rites"), ("look", "Let the craftsmen look at it first (200)")]),
        ["saat:house"] = ("The clock that strikes by itself", "The emperor will not be parted from the clock, and only this man can wind it. He wants to rent a house beside the Xuanwu Gate.",
            [("rent", "Let him rent the house"), ("hostel", "Keep him in the hostel for envoys"), ("south", "Send him back to the south")]),
        ["komur:march"] = ("The march of the coal men", "Men with coal-black faces fill the street before the palace. They are the miners and carriers of the Western Hills. They say that the tax eunuch Wang Chao has taken the bread out of their mouths.",
            [("hear", "Carry their petition to the palace yourself"), ("clear", "Have the garrison clear the street"), ("feed", "Feed them, promise and send them home (300)")]),
        ["komur:cold"] = ("The march of the coal men", "The pits are shut and there is no coal left in the city. It is snowing, and a basket costs twice what it did.",
            [("recall", "Ask for the recall of Wang Chao"), ("price", "Fix the price of coal"), ("stock", "Sell cheaply from the state store (400)")]),
        ["barut:ash"] = ("The black cloud", "The morning sky was clear. Then the ground shook, a black cloud like a mushroom rose in the south-west, and the streets round the Wanggongchang powder works were gone.",
            [("dig", "Dig in the ruins with the garrison (400)"), ("fires", "Stop the fires first and save the houses"), ("shut", "Shut the gates, let nobody in or out")]),
        ["barut:omen"] = ("The black cloud", "The scholars write that Heaven has given a warning, and they point at the eunuch Wei Zhongxian. The eunuchs want those writings collected.",
            [("letters", "Let the memorials reach the palace"), ("silence", "Collect the writings"), ("silver", "Stay out of it and give silver to the homeless (500)")]),
        ["deprem:night"] = ("The last night of the year", "On the last night of the year the ground shook. The stone cathedral fell, and tiles rained into the streets. People are waiting for morning in the square, on wet mats, and now and then the ground still moves.",
            [("tents", "Send tents and rice to the square (300)"), ("walls", "See to the wall and the magazine first"), ("procession", "Walk through the streets with the archbishop")]),
        ["deprem:build"] = ("The last night of the year", "The rubble is cleared. The archbishop wants his cathedral back as it was, of stone, and high. The Chinese builders shake their heads: 'Stone below, timber above. When the ground moves, a tree bends and a stone falls.'",
            [("stone", "Build it of stone, and high (500)"), ("timber", "Listen to the Chinese builders"), ("houses", "Let the cathedral wait, houses come first")]),
        ["altindag:mandarins"] = ("The mountain of gold", "Three mandarins have come from China. They passed through the streets in litters, with drums. There is said to be a mountain of gold at Cavite, and the emperor wishes to know. Nobody in the city believes it: 'They have come to count our guns.'",
            [("show", "Take them to Cavite and let them look"), ("feast", "Feast them, give them presents and see them off (300)"), ("cane", "Silence their drums and let nobody be caned here")]),
        ["altindag:fire"] = ("The mountain of gold", "On the last day of April a fire broke out: two hundred and sixty houses, the convent of the Dominicans, the hospital and the king's stores. The soldier at the gate would not let in the Chinese who came running to help. Now everybody says that they lit it.",
            [("truth", "Have it cried in the market that the fire was an accident"), ("masons", "Hire the Chinese builders and pay for the masons (400)"), ("clear", "Pull down the Chinese houses near the wall")]),
        ["surgun:quay"] = ("Exiles from Nagasaki", "Three hundred Japanese Christians are on the ships from Nagasaki. The shogun has turned them out of the country. An old lord walks in front: Takayama Ukon, who once held a castle. He has nothing in his hands but a rosary.",
            [("salute", "Fire a salute from the wall and meet him at the gate"), ("land", "Give them land and timber at Dilao (400)"), ("quiet", "Bring them ashore quietly and spare the trade with Japan")]),
        ["surgun:fever"] = ("Exiles from Nagasaki", "Ukon lies in bed with a fever. Some officers have another plan: to send him back to Japan with an army. He thanked them all and smiled.",
            [("leave", "Leave him in peace and send a doctor"), ("plan", "Hear the officers out and unroll the charts"), ("pension", "Grant his family a pension (200)")]),
        ["altin:map"] = ("The island of gold", "Manuel de Erédia was born in Malacca; his mother was a princess from Celebes. He has come back from Goa with the title of Discoverer and says that he will find an island of gold in the south. He asks for a ship, for food and for seventy men.",
            [("ship", "Give him a small ship (400)"), ("rivers", "Let him map the rivers of the country first"), ("laugh", "Tell him that it is a sailor's tale, and send him away")]),
        ["altin:sails"] = ("The island of gold", "The boats of Johor are prowling along the coast, and the captain wants every vessel and every man. Erédia's people are waiting on the quay.",
            [("fleet", "Put his ship into the coast fleet, with him in command"), ("sail", "Let him go before he misses the wind"), ("book", "Let him write: the plants, the mines and the people of the country")]),
        ["kalyon:guests"] = ("The galleons of Manila", "Juan de Silva, the governor of Manila, has come with ten galleons. He was to join the fleet of Goa against the Dutch, but that fleet has burned long since. Five thousand hungry men are in the roads and on the quay, and the king is the same king.",
            [("welcome", "Open the gates and give them rice (400)"), ("sell", "Sell them the rice for silver"), ("aboard", "Keep the men on board")]),
        ["kalyon:fever"] = ("The galleons of Manila", "The governor came ashore ill and died in April. The fever is taking his men too. His officers want to take the body home to Manila. The captain of the fortress wants two of the galleons to stay.",
            [("keep", "Persuade two galleons to stay (300)"), ("mass", "Have a great mass said in the cathedral"), ("go", "See them all off with full holds")]),
        ["ingiliz:anchor"] = ("Four English ships", "Captain Weddell's four ships are on their way to China and ask for water. They show a letter of the truce that was signed in Goa. Nobody in the fortress likes to see an Englishman count the guns from so near.",
            [("water", "Give them water and fruit, and let them stay a week"), ("toll", "Let them into the market if they pay the customs"), ("away", "Let them anchor far out, and nobody comes ashore")]),
        ["ingiliz:freight"] = ("Four English ships", "They are on their way back. The merchants of Macau have put their goods into the English holds to get them past the Dutch blockade. Goa had forbidden it.",
            [("blind", "See nothing and land the goods"), ("fine", "Land the goods and take the fine"), ("report", "Write to Goa")]),
        ["yanga:road"] = ("Yanga's letter", "Another mule train has been robbed on the road to Veracruz. In the mountains behind Orizaba there are villages of Blacks who ran away thirty years ago. Their leader is an old man called Yanga. 'In my own country I was to be king,' he is said to tell people. Five hundred and fifty men are setting out from Puebla.",
            [("envoy", "Send a priest before the soldiers"), ("powder", "Give the company powder and mules (300)"), ("guard", "Only put guards on the caravans")]),
        ["yanga:letter"] = ("Yanga's letter", "The village burned, but nobody was caught. Yanga has sent a letter with a prisoner, and there are eleven terms in it. They want a town of their own and a governor of their own, and whoever ran away before 1608 is to be free. In return they will keep the road safe. The last sentence reads: 'We fled from the cruelty that was done to us.'",
            [("town", "Accept the terms and give them a town"), ("half", "Freedom, yes. Land, no"), ("again", "Send a second company (500)")]),
        ["japonlar:gate"] = ("An embassy from Japan", "A hundred and fifty Japanese are coming into the city. Their foreheads are shaved, their hair is tied up on top, and they wear swords. The envoy Hasekura Tsunenaga is taking his lord's letters to the king and the Pope. The whole city is in the street. The Indian chronicler Chimalpahin writes everything down in Nahuatl.",
            [("honour", "Lodge them at San Francisco and leave them their swords"), ("swords", "Take their swords, all but the envoy's"), ("feast", "A feast and bulls in the square (300)")]),
        ["japonlar:market"] = ("An embassy from Japan", "Their merchants have put up stalls: writing boxes, ironwork, cloth. They came in a ship of their own, and they want to trade directly, without Manila in between. Half of the Consulado laughs, the other half is doing sums. The archbishop, meanwhile, baptised twenty-two of them today.",
            [("license", "Write a licence for one ship"), ("font", "Find godfathers for them, and no talk of goods"), ("learn", "Bring the smiths and the box makers together (200)")]),
        ["rahibe:reply"] = ("The nun's books", "In the convent of San Jerónimo lives a nun whose poems are printed in Madrid: Sor Juana Inés de la Cruz. The bishop of Puebla has written to her under a woman's name and told her to leave worldly learning alone. She has answered. 'If Aristotle had cooked,' she says, 'he would have written a great deal more.' Her answer is going from hand to hand.",
            [("copy", "Have the letter copied so that everybody can read it"), ("visit", "Go to the convent grille and ask her for a poem"), ("silent", "Stay out of it, this is the Church's business")]),
        ["rahibe:books"] = ("The nun's books", "Archbishop Aguiar y Seixas will not even look at a woman. Now he wants the nun's books: four thousand volumes, astrolabes, musical instruments. They are to be sold and the money given to the poor. The nun is at the door. 'I give to the poor too,' she says. 'But who is going to read these?'",
            [("buy", "Buy the books yourself and leave them in the convent (600)"), ("university", "Let the university buy them and put her name on them"), ("sell", "Sell them and buy maize")]),
        ["sandiklar:chest"] = ("The chests under the floor", "Masons have opened the floor of a ruined house behind Sankore and found a chest. It is full of books, each of them wrapped in leather. The owner is one of the men who were taken to Marrakesh in chains seven years ago. The soldiers want to carry the chest to the kasbah.",
            [("family", "Give the chest to the owner's sister"), ("copy", "Have the books copied first, then give them back (300)"), ("kasbah", "Let it go to the kasbah")]),
        ["sandiklar:knock"] = ("The chests under the floor", "The news went round in one night. Now there is a knock at your door when it gets dark: an old man, two sisters, a tailor. They all ask the same thing. 'We have a chest too. Should we dig it up?'",
            [("seal", "Give them a paper with your seal: nobody touches a book"), ("room", "Build a locked room at Sankore (500)"), ("earth", "They had better stay in the earth")]),
        ["ahmed_baba:gate"] = ("The return of Ahmad Baba", "After fourteen years Ahmad Baba is coming home. He is fifty-one and has one camel and two saddlebags. All of Sankore is lined up along the sand. The soldiers are watching from the kasbah gate, for it was they who took him away.",
            [("ride", "Go out to meet him and carry his saddlebag"), ("house", "Have his house mended and water put at the door (300)"), ("watch", "Send the crowd home and let him go in quietly")]),
        ["ahmed_baba:books"] = ("The return of Ahmad Baba", "He had one thousand six hundred books, and all of them were taken. 'My kinsmen had bigger libraries than mine,' he says. Now he teaches in an empty room, and the students write down what he knows by heart.",
            [("scribes", "Give him copyists and paper from Ghadames (400)"), ("fetch", "Write to Marrakesh and ask for the books back"), ("guard", "Put a soldier at the door to listen to what he teaches")]),
        ["tuat_sorusu:letter"] = ("The question from Tuat", "The merchants of Tuat have written to Ahmad Baba: of the people sold in the caravans, which are free? His answer is long and stern. Bornu, Kano, Katsina, Mali and Songhay are Muslim lands, and their people are free. If there is doubt, the merchant must prove his case. He does not speak against slavery itself, but if this rule were kept, most caravans would leave empty.",
            [("read", "Have the answer read out in the market"), ("register", "Put a clerk at the gate, and let everybody give a name and a village (300)"), ("shelve", "Call it one scholar's opinion and file it")]),
        ["tuat_sorusu:rope"] = ("The question from Tuat", "A caravan is waiting at the north gate, forty people on one rope. A woman says that she is from Katsina. She names her father, her street and her mosque. The merchant holds up his bill of sale. The leader of the caravan is looking at the sun.",
            [("free", "Cut the rope and pay the merchant yourself (500)"), ("hear", "The caravan waits until the qadi has heard all forty"), ("pass", "A bill is a bill. Let them pass")]),
        ["kilavuz:prison"] = ("The pilot from the other side of the world", "A Dutch ship drifted ashore in Bungo with some twenty sick men alive on board. On Ieyasu's order her English pilot has been brought to the castle. The Portuguese say that he is a pirate and ought to hang.",
            [("hear", "Hear the pilot yourself and have him draw his chart"), ("fathers", "Take the word of the Jesuits"), ("care", "Send food and a doctor to the prison (200)")]),
        ["kilavuz:ship"] = ("The pilot from the other side of the world", "The ship has been towed to Sakai. In her hold are nineteen bronze guns, five hundred muskets and woollen cloth. The castle wants the guns, the merchants want the cloth.",
            [("guns", "Hand the guns over to the castle"), ("cloth", "Sell the cloth at auction in Senba"), ("crew", "Give the money to her crew")]),
        ["iplik:ring"] = ("White thread", "From now on one ring of merchants will buy all the raw silk of the Portuguese ship at one price. Sakai has a share, and Kyoto, and Nagasaki. Osaka is not on the list, and all Senba is on its feet.",
            [("plead", "Send envoys to Fushimi to ask for a share (300)"), ("sakai", "Buy out of Sakai's share"), ("junks", "Buy from the Chinese junks and leave the ring alone")]),
        ["iplik:looms"] = ("White thread", "The weavers have no thread left. The price goes up every week, and whoever has any hides it.",
            [("open", "Open the hoarders' storehouses and sell at a fixed price"), ("cotton", "Turn the looms to the cotton of Kawachi"), ("lend", "Lend money to the weavers (400)")]),
        ["senet:street"] = ("The market before Yodoya's door", "Every morning hundreds of men stand shouting before Yodoya's house. There is no rice, there is paper: the bills on the lords' storehouses change hands ten times a day. The price of rice has gone up.",
            [("ban", "Forbid the bills to be sold on"), ("book", "Have every bill entered in a book"), ("leave", "Leave the market alone")]),
        ["senet:empty"] = ("The market before Yodoya's door", "One lord's storehouse did not hold half the rice that is on the bills. Those who hold them are waiting at the gate.",
            [("pay", "Give the rice out of the city's store (500)"), ("lord", "Seal the lord's mansion"), ("share", "Divide what rice there is among them all")]),
        ["khusrau:ride"] = ("The prince rides out", "Khusrau, the emperor's son, left the fort at dusk. He said he was going to his grandfather's tomb. He has three hundred and fifty horsemen with him, and they took the road to Lahore.",
            [("wake", "Send word to the fort at once"), ("sure", "Wait for the morning and make sure"), ("gates", "Close the roads and collect every horse")]),
        ["khusrau:lists"] = ("The prince rides out", "The prince is beaten. The fort asks for the names of everybody who helped him.",
            [("names", "Write down every name you know"), ("few", "Name only those who have fled"), ("silent", "Send the list back empty")]),
        ["civit:farm"] = ("The indigo monopoly", "The diwan has given the sale of all indigo to one man, Manohar Das. The merchants must buy from him and the villages must sell to him.",
            [("serve", "Enforce it and seal the warehouses"), ("plead", "Write to the diwan together with the mahajans"), ("share", "Buy the city a part of the monopoly")]),
        ["civit:strike"] = ("The indigo monopoly", "The English and the Dutch have sworn to buy together or not at all. At Bayana the indigo lies in the stores, and some villages are ploughing up the crop.",
            [("buy", "Let the city buy this year's crop"), ("wait", "Wait, the foreigners will give in"), ("night", "Do not see the caravans that leave by night")]),
        ["cat:revenue"] = ("The villages rise", "The Jat villages round Mathura pay no revenue. Gokula leads them, and people say that he has twenty thousand men. The road to Agra is not safe.",
            [("army", "Ask the fort for soldiers and open the road"), ("remit", "Forgive this year's revenue"), ("escort", "Give the caravans an escort")]),
        ["cat:captive"] = ("The villages rise", "Gokula is beaten and has been brought to Agra in chains. The order is to put him to death in the open square.",
            [("obey", "Carry out the order"), ("quiet", "Keep the crowd away and do it at dawn"), ("mercy", "Ask for his life")]),
        ["feria:bread"] = ("The rising of the Feria", "The copper money has lost its worth and nobody can buy bread. The weavers of the Feria market have taken up arms and hold the gates.",
            [("granary", "Open the hoarded grain and bring the price down"), ("nobles", "Gather the nobles and the horse")]),
        ["feria:pardon"] = ("The rising of the Feria", "The square is quiet again. The leaders are in prison and the parish waits for a pardon.",
            [("forgive", "Proclaim a general pardon"), ("hang", "Hang the leaders")]),
        ["kumpanya:charter"] = ("The Brazil Company", "Father António Vieira proposes a Brazil Company of New Christians, whose capital the Holy Office may not seize.",
            [("support", "Support the Company"), ("oppose", "Oppose its monopoly of wine, flour, oil and cod")]),
        ["kumpanya:convoy"] = ("The Brazil Company", "The escort of the first convoy is weak. Shall the sugar fleet wait?",
            [("wait", "Hold it until the galleons are ready"), ("sail", "Let it sail at once")]),
        ["culfa:settle"] = ("The Armenians of Julfa", "Shah Abbas has brought the Armenians of Julfa on the Aras to Isfahan.",
            [("quarter", "Settle them south of the Zayandeh Rud (300)"), ("outside", "Leave them outside the city")]),
        ["culfa:church"] = ("The Armenians of Julfa", "The Armenians ask leave to build a church.",
            [("allow", "Give leave"), ("deny", "Refuse")]),
        ["cuhulus:harem"] = ("The accession of Suleiman", "Abbas II is dead. The harem eunuchs are raising Safi Mirza to the throne.",
            [("harem", "Back the eunuchs"), ("divan", "Defend the word of the divan")]),
        ["cuhulus:vizier"] = ("The accession of Suleiman", "The new Shah wants to change the grand vizier.",
            [("keep", "Protect the vizier"), ("replace", "Go along with the change")]),
        ["ferman:swally"] = ("The English factory", "English ships have beaten the Portuguese fleet at Swally.",
            [("english", "Give the English a quay"), ("portugal", "Keep to the Portuguese cartaz")]),
        ["ferman:roe"] = ("The English factory", "Sir Thomas Roe, envoy of King James, wants to go to the court.",
            [("escort", "Take the envoy to the court"), ("delay", "Keep him waiting")]),
        ["sur:walls"] = ("After Shivaji", "After the second sack the merchants ask for a city wall.",
            [("build", "Build the wall (500)"), ("refuse", "Let the merchants protect themselves")]),
        ["sur:factories"] = ("After Shivaji", "The European factories ask for guards of their own.",
            [("allow", "Allow the guards"), ("deny", "Mughal soldiers are enough")]),
    };

    /// court:decision → text and its two sides.
    private static readonly Dictionary<string, (string Text, string A, string B)> Courts = new()
    {
        ["venice:grain_cap"] = ("The Senate is debating a cap on the price of bread in the lagoon.", "A price cap", "A free price"),
        ["venice:arsenal"] = ("New galleys for the Arsenal, or a merchant convoy?", "Build galleys and hunt corsairs", "Form a merchant convoy"),
        ["amsterdam:levant_directie"] = ("The regents want to put the Levant trade under a directorate. Merchants oppose the privilege.", "A chartered directorate", "Trade open to all"),
        ["amsterdam:cotton_duty"] = ("The duty on cotton: the guilds want it cheap, the regents want the income.", "Raise the duty", "Lower the duty"),
        ["isfahan:silk_duty"] = ("The court makes the caravan merchants deliver to its silk monopoly. Guilds and caravans object.", "Enforce the duty", "The court gives way"),
        ["isfahan:gulf_route"] = ("Should the court send its silk by the Gulf on European ships, or by caravan to Aleppo and Izmir?", "The Gulf route", "The caravan route"),
        ["surat:concession"] = ("The port officials want to offer Izmir's merchants a customs concession. Local merchants fear the competition.", "Offer Izmir the concession", "Make no offer"),
        ["surat:pilgrim_escort"] = ("Should Europeans guard the pilgrim ships, or the port itself?", "European protection", "The port's own guard"),
    };

    private static readonly Dictionary<string, string> Favours = new()
    {
        ["muafiyet"] = "a year free of tax", ["ihale"] = "the contract for the harbour repairs",
        ["goz_yumma"] = "a blind eye to one cargo at the customs", ["atama"] = "a clerkship with the kadı for a kinsman",
    };
    private static readonly Dictionary<string, string> Powers = new()
    {
        ["levant"] = "The English Levant Company", ["felemenk"] = "The Dutch consulate", ["balyos"] = "The Venetian bailo", ["fransa"] = "The French consul",
        ["mogol"] = "Envoys of the Mongol khans", ["kore"] = "The embassy of Korea", ["kapitan"] = "The Portuguese captain-major", ["satsuma"] = "The men of Satsuma", ["voc_batavya"] = "The Dutch East India Company", ["sevilla_consulado"] = "The men of the Consulado of Seville", ["pichilingues"] = "Spies of the Dutch and English privateers", ["marakes"] = "The sultan's secret men", ["askiya"] = "The envoys of the Askia in Dendi", ["johor"] = "The Sultan of Johor", ["fujian"] = "The sea lords of Fujian",
        ["babiali"] = "The Sublime Porte", ["ispanya"] = "Habsburg Spain", ["ingiltere"] = "The English companies", ["portekiz"] = "The Portuguese",
        ["ceneviz"] = "The bankers of Genoa",
        ["hollanda"] = "The Dutch embassy", ["eic"] = "The English East India Company", ["voc"] = "The Dutch VOC",
    };
    private static string People(string id, string name) => id == "rum" && Lexicon.Coptic ? "The Coptic community" : Peoples.GetValueOrDefault(id, name);
    private static readonly Dictionary<string, string> Peoples = new()
    {
        ["rum"] = "The Greek community", ["ermeni"] = "The Armenian community", ["yahudi"] = "The Jewish community", ["frenk"] = "The Frankish merchants",
        ["osmanli"] = "The Ottoman merchants", ["katolik"] = "The Catholics", ["lutherci"] = "The Lutherans", ["fransiz"] = "The French and Walloon churches", ["hollandali"] = "The Dutch church of Austin Friars", ["puriten"] = "The Puritan congregations",
        ["yeni_hristiyan"] = "The New Christians", ["afrikali"] = "The Africans of Mocambo and their brotherhoods", ["alman"] = "The German and Flemish merchants", ["ingiliz"] = "The English merchants", ["morisko"] = "The Moriscos", ["melekler"] = "The Black brotherhood of Our Lady of the Angels", ["huguenot"] = "The Huguenots", ["flaman"] = "The tapestry weavers from Flanders", ["italyan"] = "The Italian bankers and craftsmen", ["irlandali"] = "The Irish students and priests", ["zerdust"] = "The Zoroastrians",
        ["jain"] = "The Jains and their monks", ["khatri"] = "The Khatri merchants", ["ermeni_agra"] = "The Armenian merchants", ["cizvit"] = "The Jesuits and their church",
        ["hui"] = "The Hui of Ox Street", ["lama"] = "The monks from Tibet and Mongolia", ["cizvit_pekin"] = "The Jesuits from the western ocean", ["beyaz_nilufer"] = "The White Lotus", ["honganji"] = "The congregations of the Hongan-ji", ["koreli"] = "The Korean craftsmen and captives", ["cinli"] = "The Chinese merchants", ["tagalog"] = "The Tagalogs of Tondo", ["japon"] = "The Japanese of Dilao", ["borneo"] = "The seamen of Borneo", ["keling"] = "The Tamils under the Bendahara", ["malay"] = "The Malays under the Temenggong", ["cava"] = "The Javanese of Upeh", ["kirishitan"] = "The Kirishitan",
        ["nahua"] = "San Juan Tenochtitlan and Santiago Tlatelolco", ["siyah"] = "The Black and mulatto brotherhoods", ["yeni_hristiyan"] = "The Portuguese New Christians", ["manilali"] = "The Asians of the Manila galleon",
        ["tuareg"] = "The Tuareg camps", ["gadames"] = "The merchants of Ghadames", ["fulbe"] = "The Fulbe herdsmen of Masina", ["bagli"] = "The bound families of the royal farms",
        ["banya"] = "The Bania mahajan", ["parsi"] = "The Parsis", ["bohra"] = "The Bohra community", ["avrupali"] = "The European factories",
    };
    private static readonly Dictionary<string, string> Tales = new()
    {
        ["rusvet"] = "They say the governor takes bribes in secret.", ["veba"] = "They whisper that a plague ship has come into the harbour.",
        ["komplo"] = "They say the notables are digging a pit for the governor.", ["vergi"] = "They say a new tax will be laid before long.",
        ["kitlik"] = "They say the granaries are empty and the bread will run out.",
        ["define"] = "They say that gold was found under a building site.", ["azil"] = "They say that you will soon be recalled.",
        ["kuyu"] = "They say that a well has been poisoned.", ["tercuman"] = "They say that your interpreter is paid by three embassies.",
    };
    private static readonly Dictionary<string, string> Rulers = new()
    {
        ["Ahmed el-Mansur"] = "Ahmad al-Mansur", ["Abdülmelik"] = "Abd al-Malik", ["el-Velid"] = "al-Walid", ["Muhammed eş-Şeyh"] = "Muhammad al-Shaykh", ["Ahmed el-Abbas"] = "Ahmad al-Abbas", ["Mevlay Reşid"] = "Moulay al-Rashid", ["Mevlay İsmail"] = "Moulay Ismail",
        ["Ekber"] = "Akbar", ["Cihangir"] = "Jahangir", ["Şah Cihan"] = "Shah Jahan", ["Evrengzib"] = "Aurangzeb", ["Süleyman"] = "Suleiman",
        ["İbrahim"] = "Ibrahim", ["Sultan Hüseyin"] = "Soltan Hoseyn", ["Statthaltersız dönem"] = "no stadtholder", ["Kralsız dönem"] = "the Commonwealth",
    };
    private static readonly Dictionary<string, string> Treaties = new()
        { ["dutch_berth"] = "the Dutch berth", ["grain_license"] = "the Venetian grain licence", ["venice_berth"] = "the Venetian berth" };

    private static string Town(SimState s) => (s.CityId ?? "").Split('_')[0];
    private static string Place(string id) => Lexicon.City(id + "_1600") is var c && c.Name != id + "_1600" ? c.Name : char.ToUpperInvariant(id[0]) + id[1..];
    private static string Who(SimState s, string estate) => Lexicon.Estate(estate, s.Defs);
    private static string Pick((string Id, string Text)[] list, string id, string fallback) =>
        list.FirstOrDefault(x => x.Id == id).Text ?? fallback;
    private static string With(string title, IEnumerable<string> notes) => string.Join(", ", notes) is { Length: > 0 } n ? $"{title} ({n})" : title;
    private static string Moods(SimState s, Dictionary<string, int> opinion) =>
        string.Join(", ", opinion.Where(x => x.Value != 0).Select(x => $"{Who(s, x.Key)} {x.Value:+0;−0}"));
    private static string[] Labels(Prompt p, Func<string, string?> text) =>
        [.. p.Options.Select(o => text(o.Commands[0].Target == "recuse" || o.Commands[0].Type == "recuse" ? "recuse" : o.Commands[0].Choice) ?? o.Label)];

    /// "III. Mehmed" → "Mehmed III".
    public static string Ruler(string name)
    {
        if (name == "III. William ve II. Mary") return "William III and Mary II";
        var at = name.IndexOf(". ", StringComparison.Ordinal);
        var numeral = at > 0 && at < 5 ? " " + name[..at] : "";
        var own = numeral == "" ? name : name[(at + 2)..];
        return Rulers.GetValueOrDefault(own, own) + numeral;
    }

    public static string? Blocker(SimState s, string? reason) => reason switch
    {
        null => null,
        _ when reason.Contains("azine") || reason.Contains("akçe") => "the treasury cannot bear it",
        _ when reason.Contains("özellik") => "the governor lacks the background or character for it",
        _ => "it is not open to you",
    };

    /// The English name of a foreign power or a community the simulation names in Turkish.
    public static string? Outsider(SimState s, string name)
    {
        if (Meddling.For(s.CityId).FirstOrDefault(p => p.Name == name) is { } power) return Lower(Powers.GetValueOrDefault(power.Id, name));
        return Communities.Of(s).FirstOrDefault(c => c.Name == name) is { } people ? Lower(People(people.Id, name)) : null;
    }

    /// Null when this prompt has no English entry.
    public static (string Title, string Text, string[] Labels)? For(SimState s, Prompt p)
    {
        var parts = p.Key.Split(':');
        switch (parts[0])
        {
            case "war" when s.War.Pending is { } w && Wars.TryGetValue($"{Town(s)}:{w.Event}", out var war):
                var catalogue = s.War.Find(w.Event).Options;
                return (WarNames[Town(s)], war.Text, Labels(p, id =>
                {
                    var cost = catalogue.FirstOrDefault(o => o.Id == id) is { } o ? s.War.Cost(s, o) : 0;
                    return Pick(war.Options, id, id) + (cost > 0 ? $" ({cost:N0} akçe)" : "");
                }));
            case "chain" when Chains.TryGetValue($"{parts[1]}:{parts[2]}", out var chain):
                var step = EventChains.Find(s.CityId, parts[1]).Stages.First(x => x.Id == parts[2]);
                return (chain.Title, chain.Text, Labels(p, id =>
                {
                    var option = step.Options.First(o => o.Id == id);
                    var price = EventChains.Price(s, step.Id, option);
                    string[] facts = [price > 0 ? $"{price:N0} akçe" : price < 0 ? $"+{-price:N0} akçe" : "", option.Reputation != 0 ? $"reputation {(option.Reputation > 0 ? "+" : "−")}{Math.Abs(option.Reputation):0}" : ""];
                    var said = string.Join(", ", facts.Where(f => f != ""));
                    // The sentence may carry the old amount at its end.
                    var text = System.Text.RegularExpressions.Regex.Replace(Pick(chain.Options, id, id), @"\s*\(\+?[\d,.]+( akçe)?\)$", "");
                    return said == "" ? text : $"{text} ({said})";
                }));
            case "court" when parts[2] != "concession" && Courts.TryGetValue($"{parts[1]}:{parts[2]}", out var court):
                return ($"The court of {Place(parts[1])}", $"{court.Text} Lobbying is optional and costs {ForeignCourts.LobbyCost} akçe.",
                    ["Lobby for: " + court.A, "Lobby for: " + court.B]);
            case "crisis" when s.Crisis.Pending is { } c:
                return ("Harbour privilege dispute", $"{Place(c.Challenger)} disputes the harbour privilege held by {Place(c.Holder)}.", Labels(p, id =>
                {
                    var cost = PrivilegeCrisis.Options.First(o => o.Id == id).Cost;
                    var text = id switch
                    {
                        "neutral" => "Stay neutral", "retaliate" => "Defend the privilege and retaliate", _ => "Pay for a compromise: share the turns at the quay",
                    };
                    return text + (cost > 0 ? $" ({cost:N0} akçe)" : "");
                }));
            case "declare":
                var illicit = s.Interests.Illicit(s);
                return ("Declaration of property", $"The family purse holds {s.Household.Purse:N0} akçe. The next inspection will compare it with what you declare.", Labels(p, id => id switch
                {
                    "full" => illicit > 0 ? $"Declare all of it (hand back {illicit:N0} akçe in bribes, no penalty)" : $"Declare all of it (reputation +{Interests.HonestReputation})",
                    _ => $"Declare less (if found out, reputation −{Interests.ConcealReputation})",
                }));
            case "bribe" when s.Bribes.Pending is { } bribe:
                var giver = Who(s, bribe.Estate);
                var deal = s.Cases.Of(s, "bribe");
                return (deal?.Title ?? "A secret offer", deal is not null ? Tell(deal, giver, bribe.Amount) : $"{giver} offer you {bribe.Amount:N0} akçe. In return they want {Favours.GetValueOrDefault(bribe.Favour, "a favour")}.", Labels(p, id => id switch
                {
                    "own" => null,
                    "accept" => $"Take it ({Brings(deal)}purse +{bribe.Amount:N0}, treasury −{s.Bribes.Cost(bribe):N0}; " + (s.Bribes.Strikes > 0 ? "one bribe is on your record already, a second one ends your term)" : "it may come out)"),
                    "refuse" => $"Refuse quietly ({giver} −{Bribery.Snub})",
                    "report" => $"Report it to Istanbul (reputation +{Bribery.ReportReputation}, {giver} −{Bribery.Enmity})",
                    _ => "Step aside and let the kadı refuse it",
                }));
            case "plot" when s.Plots.Active is { } plot:
                return ("Word of a plot", $"{string.Join(", ", new[] { plot.Leader }.Concat(plot.Supporters).Select(e => Who(s, e)))} are preparing a complaint against you in Istanbul. " +
                    $"It is {plot.Progress * 100:0}% ready and has a {s.Plots.AttemptChance(s, plot) * 100:0}% chance." + (s.Works.Enabled ? $" If the {Who(s, plot.Leader)} are content again ({Plot.SupporterBelow:0} or more), they let it rest." : ""), Labels(p, id => id == "investigate"
                        ? $"Investigate ({Plot.InvestigationCost} akçe, {Plot.InvestigationWeeks} weeks, {s.Plots.InvestigationChance(s) * 100:0}%)"
                        : $"Pardon them (reputation −{Plot.PardonReputation}, their leader +{Plot.Gratitude})"));
            case "meddle" when s.Meddling.Inbound is { } money:
                var taker = Who(s, money.Estate);
                return ("Foreign money", $"{Powers.GetValueOrDefault(money.Power, "A foreign power")} is handing out money among the {taker} through a local agent. It makes them bold against you.",
                    Labels(p, id => id switch
                    {
                        "expel" => $"Banish the agent ({taker} −{Meddling.ExpelOpinion})",
                        "cut" => $"Take a share (purse +{Meddling.Cut}; it counts as a bribe)",
                        _ => $"Report it to the capital (reputation +{Meddling.ReportReputation})",
                    }));
            case "community" when s.Communities.Pending is { } ask:
                var people = s.Communities.Get(s, ask.Community);
                var asking = People(ask.Community, people.Name);
                var many = asking.EndsWith('s');
                var plea = s.Cases.Of(s, "community");
                return (plea?.Title ?? "A community petition", plea is not null ? Tell(plea, asking, 0) : asking + (many ? " ask " : " asks ") + (ask.Kind == Communities.Representation
                    ? $"for a representative of {(many ? "their" : "its")} own." : $"to open shops and stores outside {(many ? "their" : "its")} quarter."), Labels(p, id =>
                {
                    if (id == "own") return null;
                    var (opinion, fee) = Communities.Outcome(s, people, ask.Kind, id);
                    return With(id switch { "grant" => "Grant it", "limited" => "Grant it in part", _ => "Refuse" },
                        new[] { id == "grant" ? Brings(plea).TrimEnd(',', ' ') : "", plea is null ? Moods(s, opinion) : "", fee > 0 ? $"fee +{fee}" : "" }.Where(x => x != ""));
                }));
            case "accession":
                return ($"A new reign: {Ruler(s.Accession.Ruler)}", "A new ruler has taken the throne. Privileges that are not renewed in time will lapse.",
                    [.. p.Options.Select(o =>
                    {
                        var grant = s.Accession.Grants.First(g => g.Key == o.Commands[0].Choice);
                        var id = grant.Key.Split(':');
                        var what = grant.Kind switch
                        {
                            "charter" => "the harbour charter",
                            "treaty" => Treaties.GetValueOrDefault(id[^1], $"the treaty with {Place(id[0])}"),
                            _ => $"the rights of {Lower(People(id[0], id[0]))}",
                        };
                        return $"Renew {what} ({grant.Fee:N0} akçe)";
                    })]);
            case "autonomy" when s.Autonomy.Open is { } demand:
                var rebel = Who(s, demand.Estate);
                var stage = demand.Level switch { 1 => "a demand", 2 => "an objection", _ => "a threat to break away" };
                return ($"Autonomy: {stage}", $"{rebel} want {(demand.Kind == "vergi" ? "a share of the taxes" : "a court and guards of their own")}.", Labels(p, id =>
                {
                    if (id == "recuse") return "Step aside and let the kadı bargain";
                    var (wage, opinion, reputation) = s.Autonomy.Terms(demand, id);
                    var notes = new List<string>();
                    if (wage > 0) notes.Add($"{wage} akçe a week for 2 years");
                    if (opinion > 0) notes.Add($"{rebel} +{opinion}");
                    if (id == "refuse") notes.Add($"{rebel} −{Autonomy.RefuseOpinion}");
                    if (reputation != 0) notes.Add($"reputation {reputation:+0;−0}");
                    if (id == "refuse" && demand.Level == 3) notes.Add($"{Autonomy.Suppression} akçe to put it down");
                    return With(id switch { "concede" => "Give way", "bargain" => "Bargain", _ => "Refuse" }, notes);
                }));
            case "embargo":
                return ("An end to the embargo?", $"{Place(parts[1])} offers {Embargo.Indemnity} akçe if you lift the embargo.", Labels(p, id => id == "accept"
                    ? $"Accept (+{Embargo.Indemnity} akçe, standing +{Embargo.LiftStanding})" : "Refuse; the embargo stands"));
            case "war_finance":
                return ("The cost of war", $"The war costs the city {WarFinance.Cost:N0} akçe this year. How will it be paid?", Labels(p, id =>
                {
                    var (opinion, now, reputation) = s.WarFinance.Outcome(s, id);
                    var notes = new List<string>();
                    if (opinion.Count > 0) notes.Add(Moods(s, opinion));
                    if (now != 0) notes.Add($"treasury {now:+#,0;−#,0}");
                    if (id == "loan") notes.Add($"repay {WarFinance.Cost * WarFinance.LoanRate:N0} over a year");
                    if (reputation != 0) notes.Add($"reputation {reputation:+0;−0}");
                    return With(id switch { "treasury" => "From the treasury", "imdad" => "Raise a war levy", "loan" => "Borrow from merchants", _ => "Sell exemptions" }, notes);
                }));
            case "rumour":
                var tale = s.Cases.Of(s, $"rumour:{parts[1]}");
                return (tale?.Title ?? "A rumour", $"{(tale is not null ? tale.Text : Tales.GetValueOrDefault(parts[1], "Talk is going round the city."))} It will be forgotten in {(p.Deadline - s.Week <= 1 ? "a week" : $"{p.Deadline - s.Week} weeks")}{(tale is null ? "" : $" ({Sim.Integration.Cases.Effect(tale)} until then)")}.",
                    [$"Deny it ({Rumours.DenyCost} akçe; if false, reputation +{Rumours.DenyReputation}; if true, −{Rumours.BackfireReputation})",
                     .. p.Options.Skip(1).Select(o => o.Commands[0].Type == "case" ? o.Label : $"{o.Label} ({s.Dangers.LevelCost(s, "hunger") + Rumours.DenyCost:N0} akçe; then it is no longer true)")]);
            case "asylum" when Refugees.TryGetValue(parts[1], out var fled):
                var folk = Asylum.Get(parts[1]);
                var home = folk.Partner == "" ? "" : Place(folk.Partner);
                return ("They ask for shelter", $"{fled.Who}, {folk.People} people, ask to settle in the city. {fled.Why}", Labels(p, id => id switch
                {
                    "accept" => With("Take them in", new[] { $"+{folk.People} people", home == "" ? "" : $"{home} −{Asylum.Standing}" }.Where(x => x != "")),
                    "extradite" => With("Hand them back", new[] { $"reputation −{Asylum.ReturnReputation}", home == "" ? "" : $"{home} +{Asylum.Standing}" }.Where(x => x != "")),
                    _ => "Turn them away",
                }));
            case "asylum-return" when s.Asylum.Demand(s) is { } back && Refugees.TryGetValue(back.Group, out var wanted):
                var claimant = Place(Asylum.Get(back.Group).Partner);
                return ("They want them back", $"{claimant} demands the {back.Added} people you took in: {Lower(wanted.Who)}.", Labels(p, id => id == "keep"
                    ? $"Protect them ({claimant} −{Asylum.Standing})" : $"Hand them over (−{back.Added} people, {claimant} +{Asylum.Standing}, reputation −{Asylum.HandOverReputation})"));
            case "lawsuit" when s.Law.Open is { } suit:
                var claim = s.Cases.Of(s, "lawsuit");
                return (claim?.Title ?? "Two deeds, one property", claim is not null ? Tell(claim, "", suit.Value).Replace("{a}", Who(s, suit.Plaintiff)).Replace("{b}", Who(s, suit.Defendant)).Replace("{deed}", Who(s, suit.Deed)) : $"A property worth {suit.Value:N0} akçe is claimed by the {Who(s, suit.Plaintiff)} and held by the {Who(s, suit.Defendant)}. The register names the {Who(s, suit.Deed)}.",
                    Labels(p, id => id == "own" ? null : id == "court" ? $"Let the judges decide (it takes months, and the loser can appeal{(claim is null ? "" : $". {Upper(Sim.Integration.Cases.Effect(claim))} until then")})"
                        : $"Give it to the {Who(s, id["divan:".Length..])} yourself (reputation −{LawCourts.DivanReputation}, no appeal)"));
            case "intel" when s.Intel.Active is { } leak:
                string Suspect(string id) => id == CounterIntel.Local ? "a clerk of your own" : $"the envoy of {Place(id)}";
                var talk = s.Cases.Of(s, "intel");
                return (talk?.Title ?? "Somebody is talking", (talk?.Text ?? "What your agents do is known to your rivals.") + (leak.Finding != "" ? $" The inquiry points to {Suspect(leak.Finding)}." : leak.FindingAt > 0 ? " The inquiry is under way." : ""),
                    Labels(p, id => id == "own" ? null : id == "investigate" ? $"Look into it ({CounterIntel.InvestigateCost} akçe, {CounterIntel.InvestigateWeeks} weeks)"
                        : $"Accuse {Suspect(id["accuse:".Length..])}" + (id.EndsWith(CounterIntel.Local) ? "" : $" (if you are wrong, their standing −{CounterIntel.WrongStanding})")));
            case "society" when s.Society.Active is { } secret:
                var founder = Who(s, secret.Founder);
                return ("A secret society", $"{founder} meet behind closed doors. {(s.Society.Bursts > 0 ? "They have already been out in the streets, and it cost you your name. " : "")}Their society has {secret.Strength * 100:0}% of the strength it needs.", Labels(p, id => id switch
                {
                    "crush" => $"Break it up ({SecretSociety.CrushCost} akçe, {founder} −{SecretSociety.CrushAnger}, and the pressure rises)",
                    "reconcile" => $"Make peace with them ({SecretSociety.ReconcileCost} akçe, {founder} +{SecretSociety.ReconcileOpinion}, and the society dissolves)",
                    _ => "Look away",
                }));
            case "vacuum":
                return ("The capital is silent", "The new ruler is not yet obeyed. If you take authority for the time being, this year's share for the capital is kept in trust.",
                    [$"Take authority for now (the men of religion +{Vacuum.CourtOpinion})"]);
            case "vacuum-settle":
                return ("The money kept in trust", $"The capital is back in order. {s.Vacuum.Escrow:N0} akçe lie in trust.", Labels(p, id => id == "pay"
                    ? $"Hand it over (reputation +{Vacuum.PayReputation})" : $"Keep it (written down as a debt, reputation −{Vacuum.KeepReputation})"));
            default:
                return null;
        }
    }

    private static readonly Dictionary<string, (string Who, string Why)> Refugees = new()
    {
        ["morisko"] = ("Moriscos driven out of Spain", "Many of them are masters of a craft."),
        ["converso"] = ("New Christian merchants from Portugal", "They bring trade, and they fear the Inquisition."),
        ["bandito"] = ("Nobles banished from Venice", "They bring trade, and Venice wants to see them punished."),
        ["huguenot"] = ("Huguenots who fled from France", "Many of them are masters of a craft."),
    };

    private static string Upper(string text) => char.ToUpperInvariant(text[0]) + text[1..];

    /// A story of the deck with its names and sums. {want|wants} follows the name before it.
    private static string Tell(Sim.Integration.Case story, string who, long sum) =>
        System.Text.RegularExpressions.Regex.Replace(story.Text.Replace("{who}", who), @"\{(\w+)\|(\w+)\}", m => m.Groups[who.EndsWith('s') ? 1 : 2].Value).Replace("{sum}", $"{sum:N0} akçe");
    private static string Brings(Sim.Integration.Case? story) => story is null || Sim.Integration.Cases.Effect(story) is "" ? "" : Sim.Integration.Cases.Effect(story) + ", ";

    private static string Lower(string text) => char.ToLowerInvariant(text[0]) + text[1..];
}

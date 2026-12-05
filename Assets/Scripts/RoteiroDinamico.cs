using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

internal sealed class RoteiroDinamico
{
    private const string NpcVisitor = "visitor_center_npc";
    private const string Direcoes = "visitor.directions";
    private const string EncerrarAtendimento = "action.conversation.finished";
    private const string AssociacaoChegada = "visitor.arrival_association";
    private const string TextoDirecoes = "Turn right. Go straight. Turn left. At the end of the block, turn right.";
    private static readonly string[] EtapasProtegidas =
    {
        Direcoes, EncerrarAtendimento, "visitor.park.release", "visitor.park.arrive",
        "visitor.park.dwell", AssociacaoChegada, "visitor.review"
    };
    private static readonly Dictionary<string, (string Id, string Tipo, string Texto, string Ponto, int Ordem)[]> PerfisVisitor =
        new(StringComparer.Ordinal)
        {
            ["A1-A2"] = new (string, string, string, string, int)[]
            {
                ("line.4BEC1B2E8906046AEACC4D3F3087965906840DA7A8850D63BA94B765553E7119.1", "line", "{{greeting}}. How can I help you?", null, 0),
                ("line.04FB2BC840ECE5B9BB83B483239E5DCF7C4AC1DBFEBECD58ADF4EB3177842448.1", "line", "Turn right and walk straight ahead. At the end of the block, turn left. Then turn right again. The park is next to the hotel.", null, 0),
                ("exercise.visitor_center_npc.walking_time.1", "exercise", null, "walking_time", 1),
                ("line.A6366B7083C1F60CF883761082F3359F997AFF9F315C705D7F31694735345949.1", "line", "It takes about ten minutes to get there on foot.", null, 0),
                ("action.exercise.walking_time.1.event", "action", null, null, 0),
                ("action.conversation.finished", "action", null, null, 0),
                ("visitor.park.release", "action", null, null, 0),
                ("visitor.park.arrive", "action", null, null, 0),
                ("visitor.park.dwell", "action", null, null, 0),
                ("visitor.arrival_association", "exercise", null, "arrival_vocabulary", 1),
                ("visitor.review", "action", null, null, 0),
            },
            ["A2"] = new (string, string, string, string, int)[]
            {
                ("line.4BEC1B2E8906046AEACC4D3F3087965906840DA7A8850D63BA94B765553E7119.1", "line", "{{greeting}}. How can I help you?", null, 0),
                ("exercise.visitor_center_npc.destination_choice.1", "exercise", null, "destination_choice", 1),
                ("action.exercise.destination_choice.1.event", "action", null, null, 0),
                ("exercise.visitor_center_npc.directions_request.1", "exercise", null, "directions_request", 1),
                ("line.C95CBF1BB237824FB9E9850BB5325736DD037DB417FEF307BBBB14FD9F3A9271.1", "line", "Turn right and go straight. Then, turn right. At the end of the block, turn left", null, 0),
                ("exercise.visitor_center_npc.walking_time.1", "exercise", null, "walking_time", 1),
                ("line.6574BCE1AF2688A2F51FBEB03F98C514C5DDFC3BF155259B20DE5E0981F42B76.1", "line", "No, it isn't far. It's about a ten-minute walk.", null, 0),
                ("exercise.visitor_center_npc.walking_time.2", "exercise", null, "walking_time", 2),
                ("action.exercise.walking_time.2.event", "action", null, null, 0),
                ("action.conversation.finished", "action", null, null, 0),
                ("visitor.park.release", "action", null, null, 0),
                ("visitor.park.arrive", "action", null, null, 0),
                ("visitor.park.dwell", "action", null, null, 0),
                ("visitor.arrival_association", "exercise", null, "arrival_vocabulary", 1),
                ("visitor.review", "action", null, null, 0),
            },
            ["A2-B1"] = new (string, string, string, string, int)[]
            {
                ("line.F8AFB91DC6DCDC9A29127D41F74542468AA43F4C976E6EEF4A6E337F48EC1D45.1", "line", "{{greeting}}. Welcome to the visitor center. How can I assist you today?", null, 0),
                ("exercise.visitor_center_npc.first_visit.1", "exercise", null, "first_visit", 1),
                ("action.exercise.first_visit.1.event", "action", null, null, 0),
                ("exercise.visitor_center_npc.directions_request.1", "exercise", null, "directions_request", 1),
                ("line.3D9F64A840A4B0C872730D89A536C32BD36AF90F04350B5DF3E3D2D9D47FADC0.1", "line", "To get there, take the first turn on your right and continue straight ahead. At the end of the block, turn left. Then, take another right. The park is next to the hotel.", null, 0),
                ("exercise.visitor_center_npc.directions_confirmation.1", "exercise", null, "directions_confirmation", 1),
                ("line.3D9F64A840A4B0C872730D89A536C32BD36AF90F04350B5DF3E3D2D9D47FADC0.2", "line", "To get there, take the first turn on your right and continue straight ahead. At the end of the block, turn left. Then, take another right. The park is next to the hotel.", null, 0),
                ("exercise.visitor_center_npc.directions_confirmation.2", "exercise", null, "directions_confirmation", 2),
                ("exercise.visitor_center_npc.transportation.1", "exercise", null, "transportation", 1),
                ("line.0671F0A9A6D3396932CF66680730F55B419CA9ABAAF13126C8B28315BB7546AD.1", "line", "The walk should take approximately ten minutes. If you prefer not to walk, you can take bus 42, which stops in front of the park.", null, 0),
                ("line.111D0C3915A87FEC805859BD2E1B779F8C977F1906C9A2478EF56723F6566010.1", "line", "I'd recommend visiting in the morning, as the park tends to get crowded in the afternoon.", null, 0),
                ("action.exercise.transportation.1.event", "action", null, null, 0),
                ("action.conversation.finished", "action", null, null, 0),
                ("visitor.park.release", "action", null, null, 0),
                ("visitor.park.arrive", "action", null, null, 0),
                ("visitor.park.dwell", "action", null, null, 0),
                ("visitor.arrival_association", "exercise", null, "arrival_vocabulary", 1),
                ("visitor.review", "action", null, null, 0),
            },
            ["B1"] = new (string, string, string, string, int)[]
            {
                ("line.A44A0CD0E142A8BDD8BAF38A9A5EC7043FC5AA4D6C408460DAB3DE0A174E436E.1", "line", "{{greeting}}. Welcome to the tourist information center. How can I help you today?", null, 0),
                ("exercise.visitor_center_npc.directions_request.1", "exercise", null, "directions_request", 1),
                ("line.8999855C88622183921B3E7191E5894001B3572AEFF2E172D0FF2F993AED0475.1", "line", "Take the first turn on your right and continue straight ahead. When you reach the end of the block, turn left. Then, take a right turn. It's next to the hotel.", null, 0),
                ("exercise.visitor_center_npc.directions_confirmation.1", "exercise", null, "directions_confirmation", 1),
                ("line.8999855C88622183921B3E7191E5894001B3572AEFF2E172D0FF2F993AED0475.2", "line", "Take the first turn on your right and continue straight ahead. When you reach the end of the block, turn left. Then, take a right turn. It's next to the hotel.", null, 0),
                ("line.115ED1C363EB6866488C729CCD6594A0C93EC136D9E9D4064C1EB82BFC8A7CAF.1", "line", "If you don't feel like walking, you can also take bus 42. It stops right in front of the park.", null, 0),
                ("line.4B5578731E5E90C7990615D4B1F2EB14526077E5E3346107780DF5AFF5F7CA51.1", "line", "I'd go early, though, because it gets crowded in the afternoon.", null, 0),
                ("action.line.first_visit.event", "action", null, null, 0),
                ("action.conversation.finished", "action", null, null, 0),
                ("visitor.park.release", "action", null, null, 0),
                ("visitor.park.arrive", "action", null, null, 0),
                ("visitor.park.dwell", "action", null, null, 0),
                ("visitor.arrival_association", "exercise", null, "arrival_vocabulary", 1),
                ("visitor.review", "action", null, null, 0),
            },
        };

    private const string AssociacaoHotel = "exercise.recepcionist_hotel_npc.hotel_vocabulary.1";
    private const string EncerrarHotel = "hotel.conversation.finished";

    private static readonly Dictionary<string, (string Id, string Tipo, string Texto, string Ponto, int Ordem)[]> PerfisHotel =
        new(StringComparer.Ordinal)
        {
            ["A1"] = new (string, string, string, string, int)[]
            {
                ("hotel.line.A1.2", "line", "Would you like to pay by cash or card?", null, 0),
                ("exercise.recepcionist_hotel_npc.payment.1", "exercise", null, "payment", 1),
                ("hotel.line.A1.3", "line", "Your room is 103. It is on the first floor", null, 0),
                ("hotel.line.A1.4", "line", "Breakfast is from 7:00 a.m. to 9:00 a.m.", null, 0),
                ("hotel.line.A1.5", "line", "Checkout is on {{checkout_date}}.", null, 0),
                ("exercise.recepcionist_hotel_npc.hotel_vocabulary.1", "exercise", null, "hotel_vocabulary", 1),
                ("hotel.conversation.finished", "action", null, null, 0),
                ("hotel.review", "action", null, null, 0),
            },
            ["A1-A2"] = new (string, string, string, string, int)[]
            {
                ("hotel.line.A1-A2.3", "line", "Would you like to pay by card or cash?", null, 0),
                ("exercise.recepcionist_hotel_npc.payment.1", "exercise", null, "payment", 1),
                ("hotel.line.A1-A2.4", "line", "Your room is 206, on the second floor. Here is your room key card. Please take it from the counter.", null, 0),
                ("hotel.line.A1-A2.5", "line", "Breakfast is served from 7:00 a.m. to 10:00 a.m. in the restaurant on the first floor.", null, 0),
                ("hotel.line.A1-A2.6", "line", "Your checkout is at 12:00 p.m. on {{checkout_date}}. Enjoy your stay!", null, 0),
                ("hotel.conversation.finished", "action", null, null, 0),
                ("hotel.card.available", "action", null, null, 0),
                ("hotel.card.collected", "action", null, null, 0),
                ("exercise.recepcionist_hotel_npc.hotel_vocabulary.1", "exercise", null, "hotel_vocabulary", 1),
                ("hotel.review", "action", null, null, 0),
            },
            ["A2"] = new (string, string, string, string, int)[]
            {
                ("exercise.recepcionist_hotel_npc.reservation.1", "exercise", null, "reservation", 1),
                ("hotel.line.A2.3", "line", "Would you like to pay by card or cash?", null, 0),
                ("exercise.recepcionist_hotel_npc.payment.1", "exercise", null, "payment", 1),
                ("hotel.line.A2.4", "line", "Your room is 205, on the second floor. Here is your key card.", null, 0),
                ("hotel.line.A2.5", "line", "Breakfast is from 7:00 a.m. to 10:00 a.m. in the restaurant. It's on the first floor.", null, 0),
                ("hotel.line.A2.7", "line", "Checkout is at 12:00 p.m. on {{checkout_date}}.", null, 0),
                ("hotel.conversation.finished", "action", null, null, 0),
                ("hotel.card.available", "action", null, null, 0),
                ("hotel.card.collected", "action", null, null, 0),
                ("exercise.recepcionist_hotel_npc.hotel_vocabulary.1", "exercise", null, "hotel_vocabulary", 1),
                ("hotel.review", "action", null, null, 0),
            },
            ["A2-B1"] = new (string, string, string, string, int)[]
            {
                ("hotel.line.A2-B1.3", "line", "Great. Would you prefer to pay for your stay now or when you check out?", null, 0),
                ("exercise.recepcionist_hotel_npc.payment.1", "exercise", null, "payment", 1),
                ("hotel.line.A2-B1.room", "line", "Your room is 308, on the third floor.", null, 0),
                ("exercise.recepcionist_hotel_npc.room_key.1", "exercise", null, "room_key", 1),
                ("hotel.line.A2-B1.card", "line", "Here is your room key card. You can pick it up from the counter. The Wi-Fi password is written on it.", null, 0),
                ("exercise.recepcionist_hotel_npc.wifi.1", "exercise", null, "wifi", 1),
                ("exercise.recepcionist_hotel_npc.elevator.1", "exercise", null, "elevator", 1),
                ("hotel.line.A2-B1.5", "line", "The elevator is around the corner, next to the restaurant.", null, 0),
                ("hotel.line.A2-B1.6", "line", "Breakfast is served from 6:30 a.m. to 10:00 a.m. You can also request room service if you prefer to eat in your room.", null, 0),
                ("hotel.line.A2-B1.8", "line", "Checkout is at 12:00 p.m. on {{checkout_date}}. If you need more time, you can request a late checkout.", null, 0),
                ("exercise.recepcionist_hotel_npc.checkout.1", "exercise", null, "checkout", 1),
                ("hotel.line.A2-B1.late-checkout-availability", "line", "Late checkout depends on availability.", null, 0),
                ("exercise.recepcionist_hotel_npc.checkout.2", "exercise", null, "checkout", 2),
                ("hotel.line.A2-B1.9", "line", "Late checkout is available until 2:00 p.m., depending on availability. Please contact the front desk in advance.", null, 0),
                ("exercise.recepcionist_hotel_npc.checkout.3", "exercise", null, "checkout", 3),
                ("hotel.conversation.finished", "action", null, null, 0),
                ("hotel.card.available", "action", null, null, 0),
                ("hotel.card.collected", "action", null, null, 0),
                ("exercise.recepcionist_hotel_npc.hotel_vocabulary.1", "exercise", null, "hotel_vocabulary", 1),
                ("hotel.review", "action", null, null, 0),
            },
            ["B1"] = new (string, string, string, string, int)[]
            {
                ("hotel.line.B1.2", "line", "I found it. You booked a double room for seven nights, with breakfast included. Is that right?", null, 0),
                ("hotel.line.B1.3", "line", "Perfect. Would you like to pay now by card or cash, or when you check out?", null, 0),
                ("exercise.recepcionist_hotel_npc.payment.1", "exercise", null, "payment", 1),
                ("action.exercise.payment.1.event", "action", null, null, 0),
                ("hotel.line.B1.4", "line", "Your room is 308, on the third floor. Here is your key card. The Wi-Fi is free, and the password is on the card.", null, 0),
                ("hotel.line.B1.5", "line", "The elevator is just around the corner, next to the restaurant.", null, 0),
                ("exercise.recepcionist_hotel_npc.breakfast.1", "exercise", null, "breakfast", 1),
                ("hotel.line.B1.6", "line", "Breakfast is served from 6:30 a.m. to 10:00 a.m. If you prefer, we can also bring it to your room.", null, 0),
                ("exercise.recepcionist_hotel_npc.breakfast.2", "exercise", null, "breakfast", 2),
                ("action.exercise.breakfast.2.event", "action", null, null, 0),
                ("exercise.recepcionist_hotel_npc.checkout.1", "exercise", null, "checkout", 1),
                ("hotel.line.B1.8", "line", "Checkout is at 12:00 p.m. on {{checkout_date}}. If you need a late checkout, please let us know in advance.", null, 0),
                ("exercise.recepcionist_hotel_npc.checkout.2", "exercise", null, "checkout", 2),
                ("hotel.line.B1.9", "line", "We can offer a late checkout until 2:00 p.m., depending on availability.", null, 0),
                ("exercise.recepcionist_hotel_npc.checkout.3", "exercise", null, "checkout", 3),
                ("action.exercise.checkout.3.event", "action", null, null, 0),
                ("exercise.recepcionist_hotel_npc.hotel_vocabulary.1", "exercise", null, "hotel_vocabulary", 1),
                ("hotel.conversation.finished", "action", null, null, 0),
                ("hotel.review", "action", null, null, 0),
            },
        };

    private const string AssociacaoLoja = "exercise.clothing_seller_npc.clothing_vocabulary.1";
    private static readonly Dictionary<string, (string Id, string Tipo, string Texto, string Ponto, int Ordem)[]> PerfisLoja =
        new(StringComparer.Ordinal)
        {
            ["A1"] = new (string, string, string, string, int)[]
            {
                ("exercise.clothing_seller_npc.shopping_request.1", "exercise", null, "shopping_request", 1),
                ("action.exercise.shopping_request.1.event", "action", null, null, 0),
                ("clothing.line.A1.1", "line", "What size do you need?", null, 0),
                ("exercise.clothing_seller_npc.size_choice.1", "exercise", null, "size_choice", 1),
                ("action.exercise.size_choice.1.event", "action", null, null, 0),
                ("clothing.line.A1.2", "line", "What color would you like?", null, 0),
                ("exercise.clothing_seller_npc.color_choice.1", "exercise", null, "color_choice", 1),
                ("action.exercise.color_choice.1.event", "action", null, null, 0),
                ("clothing.line.A1.3", "line", "Sure! Here is a blue T-shirt in size small.", null, 0),
                ("clothing.line.A1.4", "line", "Would you like to try it on?", null, 0),
                ("exercise.clothing_seller_npc.fitting.1", "exercise", null, "fitting", 1),
                ("clothing.fitting.open", "action", null, null, 0),
                ("clothing.line.A1.5", "line", "How does it fit?", null, 0),
                ("clothing.fitting.wait", "action", null, null, 0),
                ("exercise.clothing_seller_npc.fit_feedback.1", "exercise", null, "fit_feedback", 1),
                ("action.exercise.fit_feedback.1.event", "action", null, null, 0),
                ("clothing.line.A1.6", "line", "I'll bring you a larger one.", null, 0),
                ("clothing.line.A1.7", "line", "Here is a larger one. Would you like to buy it?", null, 0),
                ("exercise.clothing_seller_npc.purchase.1", "exercise", null, "purchase", 1),
                ("clothing.line.A1.8", "line", "Of course! Would you like a bag?", null, 0),
                ("exercise.clothing_seller_npc.bag_choice.1", "exercise", null, "bag_choice", 1),
                ("action.exercise.bag_choice.1.event", "action", null, null, 0),
                ("clothing.line.A1.9", "line", "Thank you. Have a nice day!", null, 0),
                ("exercise.clothing_seller_npc.clothing_vocabulary.1", "exercise", null, "clothing_vocabulary", 1),
                ("clothing.review", "action", null, null, 0),
            },
            ["A1-A2"] = new (string, string, string, string, int)[]
            {
                ("exercise.clothing_seller_npc.shopping_request.1", "exercise", null, "shopping_request", 1),
                ("action.exercise.shopping_request.1.event", "action", null, null, 0),
                ("clothing.line.A1-A2.2", "line", "This T-shirt is available in blue, black, and white. What size do you wear?", null, 0),
                ("exercise.clothing_seller_npc.size_choice.1", "exercise", null, "size_choice", 1),
                ("action.exercise.size_choice.1.event", "action", null, null, 0),
                ("clothing.line.A1-A2.3", "line", "The medium is twenty-eight dollars. Would you like to try it on?", null, 0),
                ("exercise.clothing_seller_npc.fitting.1", "exercise", null, "fitting", 1),
                ("clothing.fitting.open", "action", null, null, 0),
                ("clothing.line.A1-A2.4", "line", "How does it feel? Is it too tight?", null, 0),
                ("clothing.fitting.wait", "action", null, null, 0),
                ("exercise.clothing_seller_npc.fit_feedback.1", "exercise", null, "fit_feedback", 1),
                ("exercise.clothing_seller_npc.fit_feedback.2", "exercise", null, "fit_feedback", 2),
                ("action.exercise.fit_feedback.2.event", "action", null, null, 0),
                ("clothing.line.A1-A2.5", "line", "No problem! I can bring you a larger size.", null, 0),
                ("clothing.line.A1-A2.6", "line", "Here is the larger one. Would you like to purchase it?", null, 0),
                ("exercise.clothing_seller_npc.purchase.1", "exercise", null, "purchase", 1),
                ("clothing.line.A1-A2.7", "line", "The total is $144. Would you like to pay by cash or card?", null, 0),
                ("exercise.clothing_seller_npc.payment.1", "exercise", null, "payment", 1),
                ("action.exercise.payment.1.event", "action", null, null, 0),
                ("clothing.line.A1-A2.8", "line", "Thank you! Have a nice day!", null, 0),
                ("exercise.clothing_seller_npc.clothing_vocabulary.1", "exercise", null, "clothing_vocabulary", 1),
                ("clothing.review", "action", null, null, 0),
            },
            ["A2"] = new (string, string, string, string, int)[]
            {
                ("exercise.clothing_seller_npc.shopping_request.1", "exercise", null, "shopping_request", 1),
                ("action.exercise.shopping_request.1.event", "action", null, null, 0),
                ("clothing.line.A2.2", "line", "How about this shirt? It's one of our most popular models", null, 0),
                ("clothing.line.A2.3", "line", "Yes! We have it in black and white. What size do you usually wear?", null, 0),
                ("exercise.clothing_seller_npc.size_choice.1", "exercise", null, "size_choice", 1),
                ("action.exercise.size_choice.1.event", "action", null, null, 0),
                ("clothing.line.A2.4", "line", "Great! Let me check. We have a medium in black. It's thirty-five dollars.", null, 0),
                ("exercise.clothing_seller_npc.fitting.1", "exercise", null, "fitting", 1),
                ("clothing.fitting.open", "action", null, null, 0),
                ("clothing.line.A2.5", "line", "Of course! You can try it on.", null, 0),
                ("clothing.line.A2.6", "line", "How does it fit?", null, 0),
                ("clothing.fitting.wait", "action", null, null, 0),
                ("exercise.clothing_seller_npc.fit_feedback.1", "exercise", null, "fit_feedback", 1),
                ("action.exercise.fit_feedback.1.event", "action", null, null, 0),
                ("clothing.line.A2.7", "line", "Of course! I have a large one.", null, 0),
                ("exercise.clothing_seller_npc.fit_feedback.2", "exercise", null, "fit_feedback", 2),
                ("clothing.line.A2.8", "line", "Would you like to buy it?", null, 0),
                ("exercise.clothing_seller_npc.purchase.1", "exercise", null, "purchase", 1),
                ("clothing.line.A2.9", "line", "Great! That will be thirty-five dollars. How would you like to pay?", null, 0),
                ("exercise.clothing_seller_npc.payment.1", "exercise", null, "payment", 1),
                ("action.exercise.payment.1.event", "action", null, null, 0),
                ("clothing.line.A2.10", "line", "Perfect! Thank you for shopping with us. Have a great day!", null, 0),
                ("exercise.clothing_seller_npc.clothing_vocabulary.1", "exercise", null, "clothing_vocabulary", 1),
                ("clothing.review", "action", null, null, 0),
            },
            ["A2-B1"] = new (string, string, string, string, int)[]
            {
                ("exercise.clothing_seller_npc.shopping_request.1", "exercise", null, "shopping_request", 1),
                ("action.exercise.shopping_request.1.event", "action", null, null, 0),
                ("clothing.line.A2-B1.2", "line", "We have a navy blazer that might suit the occasion. It can be combined with different types of trousers.", null, 0),
                ("exercise.clothing_seller_npc.garment_care.1", "exercise", null, "garment_care", 1),
                ("action.exercise.garment_care.1.event", "action", null, null, 0),
                ("clothing.line.A2-B1.3", "line", "It is made from a cotton blend. It is lightweight and comfortable, but it should be dry cleaned.", null, 0),
                ("clothing.line.A2-B1.4", "line", "We also have matching navy trousers. Would you like to see them?", null, 0),
                ("exercise.clothing_seller_npc.price.1", "exercise", null, "price", 1),
                ("action.exercise.price.1.event", "action", null, null, 0),
                ("clothing.line.A2-B1.5", "line", "The trousers are fifty-five dollars, and the blazer is eighty-nine.", null, 0),
                ("clothing.line.A2-B1.6", "line", "Would you like to try both pieces on before deciding?", null, 0),
                ("exercise.clothing_seller_npc.fitting.1", "exercise", null, "fitting", 1),
                ("clothing.fitting.open", "action", null, null, 0),
                ("clothing.line.A2-B1.7", "line", "How do they fit? Is there anything you would like to change?", null, 0),
                ("clothing.fitting.wait", "action", null, null, 0),
                ("exercise.clothing_seller_npc.fit_feedback.1", "exercise", null, "fit_feedback", 1),
                ("action.exercise.fit_feedback.1.event", "action", null, null, 0),
                ("clothing.line.A2-B1.8", "line", "Certainly! I'll bring you a different size. How does it fit now?", null, 0),
                ("exercise.clothing_seller_npc.fit_feedback.2", "exercise", null, "fit_feedback", 2),
                ("clothing.line.A2-B1.9", "line", "Would you like to purchase both pieces, or just the blazer?", null, 0),
                ("exercise.clothing_seller_npc.purchase.1", "exercise", null, "purchase", 1),
                ("clothing.line.A2-B1.10", "line", "The total is one hundred and forty-four dollars. Would you prefer to pay by card or cash?", null, 0),
                ("exercise.clothing_seller_npc.payment.1", "exercise", null, "payment", 1),
                ("action.exercise.payment.1.event", "action", null, null, 0),
                ("clothing.line.A2-B1.11", "line", "Thank you for choosing our store! I hope you enjoy your new outfit.", null, 0),
                ("exercise.clothing_seller_npc.clothing_vocabulary.1", "exercise", null, "clothing_vocabulary", 1),
                ("clothing.review", "action", null, null, 0),
            },
            ["B1"] = new (string, string, string, string, int)[]
            {
                ("exercise.clothing_seller_npc.shopping_request.1", "exercise", null, "shopping_request", 1),
                ("action.exercise.shopping_request.1.event", "action", null, null, 0),
                ("clothing.line.B1.2", "line", "I think this blazer could be a good option. It has a smart-casual design and can be combined with different types of trousers.", null, 0),
                ("exercise.clothing_seller_npc.product_recommendation.1", "exercise", null, "product_recommendation", 1),
                ("action.exercise.product_recommendation.1.event", "action", null, null, 0),
                ("clothing.line.B1.3", "line", "Yes, we have it in navy. It's made from a cotton blend, and we recommend dry cleaning to keep the fabric in good condition.", null, 0),
                ("clothing.line.B1.4", "line", "Would you like to see some trousers that would match the blazer?", null, 0),
                ("clothing.line.B1.5", "line", "Certainly! We have these navy trousers for seventy-five dollars. They match the blazer quite well.", null, 0),
                ("exercise.clothing_seller_npc.purchase.1", "exercise", null, "purchase", 1),
                ("clothing.line.B1.6", "line", "Would you like to try both pieces on before making a decision?", null, 0),
                ("exercise.clothing_seller_npc.fitting.1", "exercise", null, "fitting", 1),
                ("action.exercise.fitting.1.event", "action", null, null, 0),
                ("clothing.fitting.open", "action", null, null, 0),
                ("clothing.line.B1.7", "line", "How do they fit? Are you comfortable with them?", null, 0),
                ("clothing.fitting.wait", "action", null, null, 0),
                ("exercise.clothing_seller_npc.fit_feedback.1", "exercise", null, "fit_feedback", 1),
                ("clothing.line.B1.8", "line", "Of course! I'll get a larger size for you. Just a moment, please.", null, 0),
                ("clothing.line.B1.9", "line", "How about this one? Does it feel more comfortable?", null, 0),
                ("exercise.clothing_seller_npc.fit_feedback.2", "exercise", null, "fit_feedback", 2),
                ("action.exercise.fit_feedback.2.event", "action", null, null, 0),
                ("clothing.line.B1.10", "line", "Great! Would you like to purchase the blazer and the trousers?", null, 0),
                ("exercise.clothing_seller_npc.purchase.2", "exercise", null, "purchase", 2),
                ("clothing.line.B1.11", "line", "Excellent choice! The total is one hundred and sixty-four dollars. Would you like to pay by card or cash?", null, 0),
                ("exercise.clothing_seller_npc.price.2", "exercise", null, "price", 2),
                ("action.exercise.price.2.event", "action", null, null, 0),
                ("exercise.clothing_seller_npc.payment.1", "exercise", null, "payment", 1),
                ("clothing.line.B1.12", "line", "Perfect! Your purchase is complete. Thank you for shopping with us. I hope you enjoy your new outfit!", null, 0),
                ("exercise.clothing_seller_npc.clothing_vocabulary.1", "exercise", null, "clothing_vocabulary", 1),
                ("clothing.review", "action", null, null, 0),
            },
        };

    private const string AssociacaoCollege = "exercise.secretary_college_npc.enrollment_vocabulary.1";
    private static readonly Dictionary<string, (string Id, string Tipo, string Texto, string Ponto, int Ordem)[]> PerfisCollege =
        new(StringComparer.Ordinal)
        {
            ["A1"] = new (string, string, string, string, int)[]
            {
                ("college.reception.start", "action", null, null, 0),
                ("college.reception.line.A1.1.1", "line", "The secretary's office is on the first floor", null, 0),
                ("exercise.recepcionist_college_npc.directions_request.1", "exercise", null, "directions_request", 1),
                ("college.reception.line.A1.2.1", "line", "Go straight and turn right.", null, 0),
                ("college.reception.finished", "action", null, null, 0),
                ("college.secretary.start", "action", null, null, 0),
                ("college.secretary.line.A1.1.1", "line", "What is your name?", null, 0),
                ("college.secretary.line.A1.2.1", "line", "What course do you want?", null, 0),
                ("college.secretary.line.A1.3.1", "line", "What is your date of birth?", null, 0),
                ("college.secretary.line.A1.4.1", "line", "Your registration is done.", null, 0),
                ("college.secretary.line.A1.5.1", "line", "It is R$500 per month.", null, 0),
                ("college.secretary.line.A1.6.1", "line", "Classes start on February 10th.", null, 0),
                ("exercise.secretary_college_npc.classroom.1", "exercise", null, "classroom", 1),
                ("college.secretary.line.A1.7.1", "line", "Your classroom is room 204. It is on the second floor.", null, 0),
                ("exercise.secretary_college_npc.enrollment_vocabulary.1", "exercise", null, "enrollment_vocabulary", 1),
                ("college.secretary.finished", "action", null, null, 0),
                ("college.review", "action", null, null, 0),
            },
            ["A1-A2"] = new (string, string, string, string, int)[]
            {
                ("college.reception.start", "action", null, null, 0),
                ("college.reception.line.A1-A2.1.1", "line", "The secretary's office is on the first floor. Go straight and turn right after the reception desk.", null, 0),
                ("college.reception.line.A1-A2.2.1", "line", "You will see the secretary's office at the end of the hallway. She can help you with your enrollment.", null, 0),
                ("exercise.recepcionist_college_npc.directions_clarification.1", "exercise", null, "directions_clarification", 1),
                ("college.reception.line.A1-A2.1.2", "line", "The secretary's office is on the first floor. Go straight and turn right after the reception desk.", null, 0),
                ("college.reception.line.A1-A2.2.2", "line", "You will see the secretary's office at the end of the hallway. She can help you with your enrollment.", null, 0),
                ("college.reception.line.A1-A2.3.1", "line", "If you have any questions, you can come back here. Have a nice day!", null, 0),
                ("college.reception.finished", "action", null, null, 0),
                ("college.secretary.start", "action", null, null, 0),
                ("college.secretary.line.A1-A2.1.1", "line", "Could you tell me your full name, please?", null, 0),
                ("college.secretary.line.A1-A2.2.1", "line", "Which course would you like to enroll in?", null, 0),
                ("college.secretary.line.A1-A2.3.1", "line", "Thank you. Could you also provide your date of birth?", null, 0),
                ("college.secretary.line.A1-A2.4.1", "line", "Your enrollment in Computer Science is complete.", null, 0),
                ("college.secretary.line.A1-A2.5.1", "line", "The tuition fee is R$500 per month. Classes start on February tenth.", null, 0),
                ("exercise.secretary_college_npc.classroom.1", "exercise", null, "classroom", 1),
                ("college.document.offer", "action", null, null, 0),
                ("college.secretary.line.A1-A2.6.1", "line", "Your first classroom is room 204, on the second floor. You can follow the signs near the stairs.", null, 0),
                ("exercise.secretary_college_npc.enrollment_vocabulary.1", "exercise", null, "enrollment_vocabulary", 1),
                ("college.secretary.finished", "action", null, null, 0),
                ("college.document.wait", "action", null, null, 0),
                ("college.review", "action", null, null, 0),
            },
            ["A2"] = new (string, string, string, string, int)[]
            {
                ("college.reception.start", "action", null, null, 0),
                ("college.reception.line.A2.1.1", "line", "The secretary's office is on the first floor. Go straight and take the first door on your right.", null, 0),
                ("exercise.recepcionist_college_npc.directions_clarification.1", "exercise", null, "directions_clarification", 1),
                ("college.reception.line.A2.1.2", "line", "The secretary's office is on the first floor. Go straight and take the first door on your right.", null, 0),
                ("college.reception.line.A2.2.1", "line", "You're welcome. Have a nice day!", null, 0),
                ("college.reception.finished", "action", null, null, 0),
                ("college.secretary.start", "action", null, null, 0),
                ("college.secretary.line.A2.1.1", "line", "Could I have your name, please?", null, 0),
                ("college.secretary.line.A2.2.1", "line", "Which course would you like to study?", null, 0),
                ("college.secretary.line.A2.3.1", "line", "What is your date of birth?", null, 0),
                ("college.secretary.line.A2.4.1", "line", "Thank you. Your registration is complete. You are now enrolled in Computer Science.", null, 0),
                ("college.secretary.line.A2.5.1", "line", "The tuition is R$500 per month.", null, 0),
                ("college.secretary.line.A2.6.1", "line", "Classes start on February fifth.", null, 0),
                ("exercise.secretary_college_npc.classroom.1", "exercise", null, "classroom", 1),
                ("college.secretary.line.A2.7.1", "line", "Your classroom is room two hundred four, on the second floor.", null, 0),
                ("exercise.secretary_college_npc.classroom.2", "exercise", null, "classroom", 2),
                ("exercise.secretary_college_npc.enrollment_vocabulary.1", "exercise", null, "enrollment_vocabulary", 1),
                ("college.secretary.finished", "action", null, null, 0),
                ("college.review", "action", null, null, 0),
            },
            ["A2-B1"] = new (string, string, string, string, int)[]
            {
                ("college.reception.start", "action", null, null, 0),
                ("college.reception.line.A2-B1.1.1", "line", "Her office is on the first floor. Walk past the reception desk and take the hallway on your right.", null, 0),
                ("college.reception.line.A2-B1.2.1", "line", "Continue to the end of the hallway. You will find her office on your left, next to the administrative office.", null, 0),
                ("exercise.recepcionist_college_npc.directions_clarification.1", "exercise", null, "directions_clarification", 1),
                ("college.reception.line.A2-B1.3.1", "line", "She can assist you with enrollment and answer questions about the courses.", null, 0),
                ("exercise.recepcionist_college_npc.route_confirmation.1", "exercise", null, "route_confirmation", 1),
                ("college.reception.line.A2-B1.4.1", "line", "If you have trouble finding the office, feel free to come back and ask me for help.", null, 0),
                ("college.reception.finished", "action", null, null, 0),
                ("college.secretary.start", "action", null, null, 0),
                ("college.secretary.line.A2-B1.1.1", "line", "Of course. Could you provide your full name and date of birth?", null, 0),
                ("college.secretary.line.A2-B1.2.1", "line", "Thank you. I found your application. You are applying for the Computer Science program, correct?", null, 0),
                ("college.secretary.line.A2-B1.3.1", "line", "Before I finalize your enrollment, I'd like to confirm that all your information is correct.", null, 0),
                ("college.secretary.line.A2-B1.4.1", "line", "Everything is confirmed. Your enrollment is now complete. The tuition fee is R$500 per month.", null, 0),
                ("college.document.offer", "action", null, null, 0),
                ("college.secretary.line.A2-B1.5.1", "line", "The semester begins on February fifteenth. Your first class will take place in room 325.", null, 0),
                ("college.secretary.line.A2-B1.Sala325Andar.1", "line", "Room 325 is on the third floor.", null, 0),
                ("exercise.secretary_college_npc.classroom.1", "exercise", null, "classroom", 1),
                ("exercise.secretary_college_npc.classroom.2", "exercise", null, "classroom", 2),
                ("college.secretary.line.A2-B1.Sala325Trajeto.1", "line", "Go up the stairs and follow the signs along the hallway.", null, 0),
                ("college.secretary.line.A2-B1.7.1", "line", "Do you have any other questions about your enrollment or class schedule?", null, 0),
                ("exercise.secretary_college_npc.classroom.3", "exercise", null, "classroom", 3),
                ("exercise.secretary_college_npc.enrollment_vocabulary.1", "exercise", null, "enrollment_vocabulary", 1),
                ("college.secretary.finished", "action", null, null, 0),
                ("college.document.wait", "action", null, null, 0),
                ("college.review", "action", null, null, 0),
            },
            ["B1"] = new (string, string, string, string, int)[]
            {
                ("college.reception.start", "action", null, null, 0),
                ("college.reception.line.B1.1.1", "line", "Are you a new student?", null, 0),
                ("college.reception.line.B1.2.1", "line", "The secretary's office is on the first floor. Go straight past the reception desk and you'll see a door on your right. The secretary can help you with enrollment inside.", null, 0),
                ("exercise.recepcionist_college_npc.directions_clarification.1", "exercise", null, "directions_clarification", 1),
                ("college.reception.line.B1.2.2", "line", "The secretary's office is on the first floor. Go straight past the reception desk and you'll see a door on your right. The secretary can help you with enrollment inside.", null, 0),
                ("college.reception.line.B1.3.1", "line", "If you get lost, just come back and I'll help you.", null, 0),
                ("college.reception.finished", "action", null, null, 0),
                ("college.secretary.start", "action", null, null, 0),
                ("college.secretary.line.B1.1.1", "line", "Could you give me your full name, please?", null, 0),
                ("college.secretary.line.B1.2.1", "line", "Could you also give me your date of birth?", null, 0),
                ("college.secretary.line.B1.3.1", "line", "Thank you. I just need to confirm a few details. You are enrolling in Computer Science, correct?", null, 0),
                ("college.secretary.line.B1.4.1", "line", "Your enrollment is complete. Your tuition will be 500 dollars per month.", null, 0),
                ("exercise.secretary_college_npc.class_start.1", "exercise", null, "class_start", 1),
                ("college.class_start.completed", "action", null, null, 0),
                ("college.secretary.line.B1.5.1", "line", "Classes start on February fifteenth in room four hundred twenty.", null, 0),
                ("exercise.secretary_college_npc.classroom.1", "exercise", null, "classroom", 1),
                ("exercise.secretary_college_npc.classroom.2", "exercise", null, "classroom", 2),
                ("college.secretary.line.B1.6.1", "line", "Room 420 is on the third floor, just go up the stairs. Good luck with your classes!", null, 0),
                ("exercise.secretary_college_npc.enrollment_vocabulary.1", "exercise", null, "enrollment_vocabulary", 1),
                ("college.secretary.finished", "action", null, null, 0),
                ("college.review", "action", null, null, 0),
            },
        };

    private static readonly HashSet<string> TiposExercicio = new(StringComparer.Ordinal)
    {
        "Speaking", "Writing", "Alternatives", "PhraseCompletion", "CreateSentences", "Association"
    };
    private static readonly Regex Chave = new(@"\A[A-Za-z0-9][A-Za-z0-9_.:-]{0,127}\z");

    private sealed class Etapa
    {
        internal readonly string Id, Tipo, Texto, Npc;
        internal readonly ExerciseApiDTO Exercicio;

        internal Etapa(string id, string tipo, string texto, ExerciseApiDTO exercicio, string npc)
        {
            Id = id;
            Tipo = tipo;
            Texto = texto;
            Exercicio = exercicio;
            Npc = npc;
        }
    }

    private readonly Etapa[] etapas;

    private readonly Dictionary<string, ExerciseApiDTO> exercicios;

    private RoteiroDinamico(Etapa[] etapas)
    {
        this.etapas = etapas;
        exercicios = etapas.Where(e => e.Exercicio != null).ToDictionary(e => e.Id, e => e.Exercicio, StringComparer.Ordinal);
    }

    internal string NpcDaEtapa(string id) => etapas.FirstOrDefault(e => e.Id == id)?.Npc;

    internal IEnumerable<string> PlanoAvaliavel => etapas.Where(e => e.Exercicio != null).Select(e => e.Id);

    internal (TipoExercicio Tipo, ExercicioBase Modelo) ObterExercicio(string stepId)
    {
        if (!exercicios.TryGetValue(stepId, out var dto))
            throw new ArgumentException("Etapa avaliavel fora do manifesto fixado.", nameof(stepId));
        var tipo = dto.ConvertToExecutable(out var modelo);
        return (tipo, modelo);
    }

    internal AvaliacaoRoteiroDinamico CriarAvaliacaoEmTeste() => new(this);

    internal static RoteiroDinamico ParaTesteVisitorA1(JObject manifesto, string digestExistente = null)
    {
        if (!Inteiro(manifesto?["scenario_id"], 6))
            throw new InvalidDataException("O piloto atual exige um manifesto do Visitor Center.");
        return ValidarManifesto(manifesto, digestExistente);
    }

    internal static RoteiroDinamico ValidarManifesto(JObject manifesto, string digestExistente = null,
        Func<string, string> contexto = null)
    {
        bool hotel = Inteiro(manifesto?["scenario_id"], 4);
        bool loja = Inteiro(manifesto?["scenario_id"], 3);
        bool college = Inteiro(manifesto?["scenario_id"], 8);
        int cenario = college ? 8 : loja ? 3 : hotel ? 4 : 6;
        string nivel = Texto(manifesto?["level"]);
        bool visitorA1 = cenario == 6 && nivel == "A1";
        var perfil = college ? PerfisCollege.GetValueOrDefault(nivel) : loja ? PerfisLoja.GetValueOrDefault(nivel) : hotel ? PerfisHotel.GetValueOrDefault(nivel) : visitorA1
            ? EtapasProtegidas.Select(id => (Id: id,
                Tipo: id == Direcoes ? "line" : id == AssociacaoChegada ? "exercise" : "action",
                Texto: id == Direcoes ? TextoDirecoes : null, Ponto: (string)null, Ordem: 0)).ToArray()
            : PerfisVisitor.GetValueOrDefault(nivel);
        if (perfil == null || manifesto == null || (!Campos(manifesto, "execution_format", "scenario_id", "level", "steps")
            && !(Campos(manifesto, "execution_format", "scenario_id", "level", "steps", "missions")
                && manifesto["missions"] is JArray missoes && missoes.Count == CatalogoMissoes.ChavesEsperadas(CheckpointJogo.NomeCenario(cenario), nivel).Count))
            || !Inteiro(manifesto["execution_format"], 2) || !Inteiro(manifesto["scenario_id"], cenario)
            || (!visitorA1 && manifesto["missions"] is not JArray) || manifesto["steps"] is not JArray passos
            || passos.Count < perfil.Length || passos.Count > 512)
            throw new InvalidDataException("Manifesto de teste fora do perfil do formato 2.");

        var etapas = new List<Etapa>(passos.Count);
        var ids = new HashSet<string>(StringComparer.Ordinal);
        var protegidas = perfil.ToDictionary(p => p.Id, StringComparer.Ordinal);
        var missoesEsperadas = (college ? MissoesCollege.Criar(nivel) : loja ? MissoesClothingStore.Criar(nivel) : hotel ? MissoesHotel.Criar(nivel) : MissoesVisitorCenter.Criar(nivel))?.Definicoes;
        if (!visitorA1)
        {
            var definicoes = new CatalogoMissoes(manifesto["missions"].ToObject<List<CatalogoMissoes.Definicao>>(),
                nivel, CheckpointJogo.NomeCenario(cenario)).Definicoes;
            if (!definicoes.Select(IdentidadeMissao).SequenceEqual(missoesEsperadas.Select(IdentidadeMissao)))
                throw new InvalidDataException("As regras da miss?o divergem do perfil do n?vel.");
        }
        int fimAtendimento = Array.FindIndex(perfil, p => p.Id == (college ? AssociacaoCollege : loja ? AssociacaoLoja : hotel ? EncerrarHotel : EncerrarAtendimento));
        if (hotel)
            fimAtendimento = Math.Min(fimAtendimento, Array.FindIndex(perfil, p => p.Id == AssociacaoHotel));
        string ator = college ? MissoesCollege.Recepcao : loja ? MissoesClothingStore.NpcKey : hotel ? MissoesHotel.Recepcao : NpcVisitor;
        string associacao = college ? AssociacaoCollege : loja ? AssociacaoLoja : hotel ? AssociacaoHotel : AssociacaoChegada;
        int protecao = 0;
        foreach (var passo in passos)
        {
            if (passo is not JObject etapa)
                throw new InvalidDataException("Etapa invalida.");

            string id = Texto(etapa["step_id"]);
            string tipo = Texto(etapa["kind"]);
            if (college && id == "college.secretary.start") ator = MissoesCollege.Secretaria;
            if (!Chave.IsMatch(id) || !ids.Add(id) || Texto(etapa["npc"]) != ator)
                throw new InvalidDataException($"Identidade duplicada ou ator invalido: {id}.");

            bool protegida = protegidas.TryGetValue(id, out var regra);
            if (protegida)
            {
                if (protecao >= perfil.Length || id != perfil[protecao].Id || tipo != regra.Tipo)
                    throw new InvalidDataException($"Ordem ou tipo de etapa protegida invalido: {id}.");
                protecao++;
            }
            else if (protecao > fimAtendimento || tipo is not ("line" or "exercise")
                     || (college && (protecao == 0 || perfil[protecao - 1].Id is
                         "college.reception.finished" or "college.document.offer")))
                throw new InvalidDataException($"Etapa pedagogica fora do atendimento: {id}.");

            switch (tipo)
            {
                case "line":
                    string fala = Texto(etapa["text"]);
                    if (!Campos(etapa, "step_id", "kind", "npc", "text")
                        || string.IsNullOrWhiteSpace(fala) || (regra.Texto != null && fala != regra.Texto))
                        throw new InvalidDataException($"Fala invalida: {id}.");
                    etapas.Add(new Etapa(id, tipo, contexto?.Invoke(fala) ?? fala, null, ator));
                    break;
                case "exercise":
                    if (!Campos(etapa, "step_id", "kind", "npc", "exercise") || etapa["exercise"] is not JObject dados)
                        throw new InvalidDataException($"Exercicio ausente: {id}.");
                    bool excecao45 = visitorA1 && id == "test.a1.thank_guide" && digestExistente ==
                        "c79764098766c9c4e030cccd59ca466c370192117212f27be175a5dc21090fd6";
                    if (regra.Ponto != null && (Texto(dados["point_key"]) != regra.Ponto || !Inteiro(dados["ordem"], regra.Ordem)))
                        throw new InvalidDataException($"Ponto obrigat?rio inv?lido: {id}.");
                    var dto = ValidarExercicio(AplicarContexto(dados, contexto), id == associacao, excecao45, cenario, nivel);
                    etapas.Add(new Etapa(id, tipo, null, dto, ator));
                    break;
                case "action":
                    if (!Campos(etapa, "step_id", "kind", "npc"))
                        throw new InvalidDataException($"Acao protegida com argumentos inesperados: {id}.");
                    etapas.Add(new Etapa(id, tipo, null, null, ator));
                    break;
            }
        }
        if (protecao != perfil.Length)
            throw new InvalidDataException("Faltam etapas protegidas no roteiro.");
        return new RoteiroDinamico(etapas.ToArray());
    }

    internal static JObject AplicarContexto(JObject dados, Func<string, string> contexto)
    {
        if (contexto == null) return dados;
        var copia = (JObject)dados.DeepClone();
        foreach (var valor in copia.Descendants().OfType<JValue>().Where(v => v.Type == JTokenType.String))
            valor.Value = contexto((string)valor);
        return copia;
    }

    private static string IdentidadeMissao(CatalogoMissoes.Definicao missao) =>
        new JArray(missao.mission_key, JToken.FromObject(missao.inicio), JToken.FromObject(missao.conclusao))
            .ToString(Formatting.None);

    private static ExerciseApiDTO ValidarExercicio(JObject dados, bool associacaoFinal, bool excecao45, int cenario, string nivel)
    {
        string ponto = Texto(dados["point_key"]);
        string pontoFinal = cenario == 8 ? "enrollment_vocabulary" : cenario == 3 ? "clothing_vocabulary" : cenario == 4 ? RecepcionistHotelNPC.VocabularioHotel : "arrival_vocabulary";
        string tipo = Texto((dados["tipo"] as JObject)?["nome"]);
        if ((dados.ContainsKey("id") && !Positivo(dados["id"])) || !Positivo(dados["ordem"]) || !Chave.IsMatch(ponto)
            || !Inteiro(dados["id_cenario"], cenario) || Texto(dados["nivel"]) != nivel
            || string.IsNullOrWhiteSpace(Texto(dados["enunciado"])) || !TiposExercicio.Contains(tipo)
            || (associacaoFinal ? ponto != pontoFinal || !Inteiro(dados["ordem"], 1) || tipo != "Association"
                : ponto == pontoFinal))
            throw new InvalidDataException("Identidade, tipo ou enunciado de exercicio invalido.");

        if (tipo == "Association" && (dados["association_pairs"] is not JArray pares || pares.Count == 0
            || pares.Any(p => p is not JObject par || string.IsNullOrWhiteSpace(Texto(par["portugues"]))
                || string.IsNullOrWhiteSpace(Texto(par["ingles"])))))
            throw new InvalidDataException("Associacao sem pares validos.");
        if (tipo == "Alternatives" && (dados["alternatives"] is not JArray alternativas
            || alternativas.Count != (excecao45 ? 3 : 4)
            || alternativas.Any(a => a is not JObject || a["correta"]?.Type != JTokenType.Boolean
                || string.IsNullOrWhiteSpace(Texto(a["description"])))
            || alternativas.Count(a => (bool)a["correta"]) != 1))
            throw new InvalidDataException("Informe quatro alternativas e uma unica resposta correta.");

        try
        {
            var dto = dados.ToObject<ExerciseApiDTO>();
            dto.ConvertToExecutable(out _);
            return dto;
        }
        catch (Exception erro) when (erro is JsonException or InvalidOperationException or ArgumentException
            or NullReferenceException or OverflowException)
        {
            throw new InvalidDataException("Exercicio nao pode ser convertido pelo apresentador existente.", erro);
        }
    }

    private static bool Campos(JObject objeto, params string[] nomes) =>
        objeto.Count == nomes.Length && nomes.All(objeto.ContainsKey);

    private static string Texto(JToken token) => token?.Type == JTokenType.String ? (string)token : "";

    private static bool Inteiro(JToken token, int valor) =>
        token?.Type == JTokenType.Integer && token.ToString(Formatting.None) == valor.ToString(System.Globalization.CultureInfo.InvariantCulture);

    private static bool Positivo(JToken token) => token?.Type == JTokenType.Integer
        && int.TryParse(token.ToString(Formatting.None), out int valor) && valor > 0;

    // This executor has no gameplay entry point until scoring, review and checkpoints support this format.
    internal Task ExecutarEmTeste(Func<string, string, Task> falar,
        Func<string, TipoExercicio, ExercicioBase, Task> exercicio,
        IReadOnlyDictionary<string, Func<Task>> acoes, CancellationToken cancelamento = default,
        string cursor = null, Func<string, Task> depoisDaEtapa = null) =>
        ExecutarTrecho(falar, exercicio, acoes, cancelamento, cursor, depoisDaEtapa);

    internal async Task ExecutarTrecho(Func<string, string, Task> falar,
        Func<string, TipoExercicio, ExercicioBase, Task> exercicio,
        IReadOnlyDictionary<string, Func<Task>> acoes, CancellationToken cancelamento = default,
        string cursor = null, Func<string, Task> depoisDaEtapa = null, Func<string, bool> pararDepois = null)
    {
        if (falar == null || exercicio == null || acoes == null
            || etapas.Where(e => e.Tipo == "action").Any(e => !acoes.TryGetValue(e.Id, out var acao) || acao == null))
            throw new InvalidOperationException("Apresentadores ou handlers protegidos ausentes.");

        if (cursor != null && !etapas.Any(etapa => etapa.Id == cursor))
            throw new InvalidDataException("O cursor nao pertence ao manifesto fixado.");
        bool iniciar = cursor == null;
        foreach (var etapa in etapas)
        {
            iniciar |= etapa.Id == cursor;
            if (!iniciar) continue;
            cancelamento.ThrowIfCancellationRequested();
            switch (etapa.Tipo)
            {
                case "line":
                    await falar(etapa.Id, etapa.Texto);
                    break;
                case "exercise":
                    var item = ObterExercicio(etapa.Id);
                    await exercicio(etapa.Id, item.Tipo, item.Modelo);
                    break;
                case "action":
                    await acoes[etapa.Id]();
                    break;
            }
            cancelamento.ThrowIfCancellationRequested();
            if (depoisDaEtapa != null) await depoisDaEtapa(etapa.Id);
            if (pararDepois?.Invoke(etapa.Id) == true) return;
        }
    }
}

#if UNITY_EDITOR
internal sealed class ApresentadorCollege
{
    internal readonly InteracaoNPC Npc;
    internal readonly ModalExercicio Modal;
    internal readonly UnityEngine.GameObject Legenda;
    internal readonly string Saudacao;
    internal readonly Func<string, bool, Task> Falar;
    internal readonly Func<TipoExercicio, ExercicioBase, Action<bool?>, CancellationToken, Action<ModalExercicio>, Task> Exercicio;
    internal readonly Action Travar;
    internal readonly Action Liberar;
    internal readonly Func<Task> Enquadrar;
    internal readonly Action Limpar;
    internal readonly Func<DocumentoCursoCollege> Documento;
    internal readonly Func<Task<bool>> ConfirmarDocumento;

    internal ApresentadorCollege(
        InteracaoNPC Npc,
        ModalExercicio Modal,
        UnityEngine.GameObject Legenda,
        string Saudacao,
        Func<string, bool, Task> Falar,
        Func<TipoExercicio, ExercicioBase, Action<bool?>, CancellationToken, Action<ModalExercicio>, Task> Exercicio,
        Action Travar,
        Action Liberar,
        Func<Task> Enquadrar,
        Action Limpar,
        Func<DocumentoCursoCollege> Documento,
        Func<Task<bool>> ConfirmarDocumento = null)
    {
        this.Npc = Npc;
        this.Modal = Modal;
        this.Legenda = Legenda;
        this.Saudacao = Saudacao;
        this.Falar = Falar;
        this.Exercicio = Exercicio;
        this.Travar = Travar;
        this.Liberar = Liberar;
        this.Enquadrar = Enquadrar;
        this.Limpar = Limpar;
        this.Documento = Documento;
        this.ConfirmarDocumento = ConfirmarDocumento;
    }
}

internal static class RoteiroCollegeDinamico
{
    private const string InicioRecepcao = "college.reception.start";
    private const string FimRecepcao = "college.reception.finished";
    private const string InicioSecretaria = "college.secretary.start";
    private const string FimSecretaria = "college.secretary.finished";
    private const string OferecerDocumento = "college.document.offer";
    private const string LerDocumento = "college.document.read";
    private const string AguardarDocumento = "college.document.wait";
    private const string InicioAulas = "college.class_start.completed";

    private static T Buscar<T>() where T : UnityEngine.Object =>
        UnityEngine.Object.FindAnyObjectByType<T>(UnityEngine.FindObjectsInactive.Include);

    private static ApresentadorCollege Apresentador(string npc) => npc switch
    {
        MissoesCollege.Recepcao => Buscar<RecepcionistCollegeNPC>()?.ApresentadorCollege(),
        MissoesCollege.Secretaria => Buscar<SecretaryCollegeNPC>()?.ApresentadorCollege(),
        _ => null
    };

    internal static bool PodeAtender(InteracaoNPC npc) =>
        CheckpointDinamicoEditor.Ativo is not { College: true } piloto || piloto.AtorCollege == npc.CheckpointNpcKey;

    internal static async Task Retomar()
    {
        if (CheckpointDinamicoEditor.Ativo is not { College: true } piloto) return;
        var snapshot = (JObject)piloto.Estado?["snapshot"];
        string cursor = (string)snapshot?["cursor"];
        int visita = SessaoCenario.Atual.Versao;
        try
        {
            if (cursor == InicioSecretaria)
            {
                Emitir(MissoesCollege.FimConversa, MissoesCollege.Recepcao);
                var selecao = Buscar<ModalSelecaoCenario>();
                if (selecao != null)
                    CheckpointJogo.AplicarPoseDaRetomada(selecao, snapshot["pose"] as JObject, MissoesCollege.Cenario, false, null);
                return;
            }

            var ator = Apresentador(piloto.AtorCollege ?? MissoesCollege.Secretaria);
            if (ator == null || ator.Npc == null)
                throw new InvalidOperationException("O NPC do checkpoint do College está indisponível.");
            await ator.Npc.ExecutarRoteiroRetomado(visita, () => Atender(piloto, ator, true),
                atendimentoConcluido: () => (bool?)piloto.Estado?["snapshot"]?["missions"]?[
                    ator.Npc.CheckpointNpcKey == MissoesCollege.Recepcao ? FimRecepcao : FimSecretaria] == true);
        }
        catch (OperationCanceledException) { }
        catch (Exception erro)
        {
            CheckpointJogo.DiagnosticarFalha("College dynamic pilot", erro, null);
        }
    }

    private static void Emitir(string tipo, string alvo) =>
        MissionManager.Instance?.RegistrarEventoCollege(tipo, alvo);

    internal static async Task Atender(CheckpointDinamicoEditor piloto, ApresentadorCollege ator, bool retomada)
    {
        var sessao = SessaoCenario.Atual;
        int visita = sessao.Versao;
        using var vida = CancellationTokenSource.CreateLinkedTokenSource(piloto.Token, ator.Npc.destroyCancellationToken);
        var token = vida.Token;
        string npc = ator.Npc.CheckpointNpcKey;
        var passos = (JArray)piloto.Manifesto["steps"];
        DocumentoCursoCollege documento = null;
        Task consulta = null;
        void Validar()
        {
            token.ThrowIfCancellationRequested();
            if (ator.Npc == null || !sessao.Permite(MissoesCollege.Cenario, visita))
                throw new OperationCanceledException();
        }
        void RegistrarConsulta()
        {
            string passo = (string)piloto.Estado?["snapshot"]?["cursor"];
            consulta = piloto.Registrar(new JObject { ["kind"] = "document_read", ["step_id"] = passo }, token);
        }
        Task Evento(string tipo, string alvo)
        {
            Emitir(tipo, alvo);
            return Task.CompletedTask;
        }

        try
        {
            Validar();
            if (!retomada && !PodeAtender(ator.Npc)) throw new OperationCanceledException();
            if (piloto.Estado == null)
                await piloto.Registrar(new JObject { ["kind"] = "start", ["greeting"] = ator.Saudacao },
                    token, aguardarServidor: !piloto.TemManifesto);
            var estado = piloto.Estado;
            var snapshot = (JObject)estado["snapshot"];
            string cursor = (string)snapshot["cursor"];
            if (cursor == null || piloto.RevisaoDeCenarioPronta(snapshot))
            {
                await piloto.ContinuarTrilha(token);
                return;
            }
            string Contexto(string fala) => fala.Replace("{{greeting}}", (string)snapshot["greeting"] ?? ator.Saudacao);
            var roteiro = RoteiroDinamico.ValidarManifesto(piloto.Manifesto, (string)estado["script_digest"], Contexto);
            if (roteiro.NpcDaEtapa(cursor) != npc)
                throw new InvalidOperationException("O checkpoint pertence a outro atendimento.");
            var avaliacao = AvaliacaoRoteiroDinamico.RestaurarEmTeste(roteiro, estado);
            var revisao = RevisaoManager.Instance;
            if (revisao == null) throw new InvalidOperationException("Revisão do College indisponível.");
            void Barra() => ProgressoNivelManager.Instance?.AtualizarVisual(piloto.Aproveitamento(avaliacao));
            var ultimaFala = passos.TakeWhile(p => (string)p["step_id"] != cursor)
                .LastOrDefault(p => (string)p["npc"] == npc && (string)p["kind"] == "line");
            string contextoExercicio = ultimaFala == null ? null : Contexto((string)ultimaFala["text"]);

            var marcos = snapshot["missions"];
            int indiceOferta = passos.IndexOf(passos.FirstOrDefault(p => (string)p["step_id"] == OferecerDocumento));
            string falaOferta = indiceOferta < 0 ? null : (string)passos[indiceOferta + 1]["step_id"];
            if (ator.Documento != null && indiceOferta >= 0)
            {
                documento = ator.Documento();
                if (documento == null)
                    throw new InvalidOperationException("Documento do College indisponível.");
                documento.Resetar();
                bool lido = (bool?)marcos?[LerDocumento] == true;
                if ((bool?)marcos?[OferecerDocumento] == true && (cursor != falaOferta || lido))
                {
                    if (!documento.Disponibilizar(sessao.Nivel))
                        throw new InvalidOperationException("Não foi possível restaurar o documento.");
                    documento.RestaurarConsulta(lido);
                }
                documento.ConsultaConfirmada += RegistrarConsulta;
            }

            if ((bool?)marcos?[FimRecepcao] == true) await Evento(MissoesCollege.FimConversa, MissoesCollege.Recepcao);
            if ((bool?)marcos?[InicioSecretaria] == true) await Evento(MissoesCollege.InicioConversa, MissoesCollege.Secretaria);
            if ((bool?)marcos?[InicioAulas] == true) await Evento(MissoesCollege.ExercicioEncerrado, MissoesCollege.InicioAulas);
            if ((bool?)marcos?[LerDocumento] == true) await Evento(MissoesCollege.Marco, MissoesCollege.DocumentoConsultado);
            if ((bool?)marcos?[FimSecretaria] == true) await Evento(MissoesCollege.FimConversa, MissoesCollege.Secretaria);

            GameProgress.EstaEmDialogo = true;
            ator.Travar();
            if (retomada)
            {
                var selecao = Buscar<ModalSelecaoCenario>();
                if (selecao != null && cursor is AguardarDocumento or "college.review")
                    CheckpointJogo.AplicarPoseDaRetomada(selecao, snapshot["pose"] as JObject, MissoesCollege.Cenario, false, null);
                else if (selecao != null)
                {
                    selecao.PosicionarJuntoAoNpcCheckpoint(ator.Npc);
                    await ator.Enquadrar();
                }
            }
            Validar();

            var acoes = new Dictionary<string, Func<Task>>
            {
                [InicioRecepcao] = () => Task.CompletedTask,
                [FimRecepcao] = () => Evento(MissoesCollege.FimConversa, MissoesCollege.Recepcao),
                [InicioSecretaria] = () => Evento(MissoesCollege.InicioConversa, MissoesCollege.Secretaria),
                [FimSecretaria] = () => Evento(MissoesCollege.FimConversa, MissoesCollege.Secretaria),
                [InicioAulas] = () => Evento(MissoesCollege.ExercicioEncerrado, MissoesCollege.InicioAulas),
                [OferecerDocumento] = () => Task.CompletedTask,
                [AguardarDocumento] = async () =>
                {
                    ator.Limpar();
                    if (!await ator.ConfirmarDocumento())
                        throw new InvalidOperationException("A consulta ao documento é obrigatória.");
                    if (consulta != null) await consulta;
                },
                ["college.review"] = () => revisao.ApresentarRevisaoDinamicaEmTeste(ator.Npc, ator.Modal,
                    ator.Legenda, avaliacao, Barra, token, piloto, id => Apresentador(roteiro.NpcDaEtapa(id)))
            };
            revisao.IniciarCenario(MissoesCollege.Cenario);
            Barra();
            await roteiro.ExecutarTrecho(async (id, fala) =>
            {
                Validar();
                contextoExercicio = fala;
                await ator.Falar(fala, id == falaOferta);
                if (consulta != null) await consulta;
            }, async (id, tipo, modelo) =>
            {
                Validar();
                bool registrado = false;
                await ator.Exercicio(tipo, modelo, correto =>
                {
                    registrado = avaliacao.RegistrarResultadoApresentado(id, correto, false, contextoExercicio);
                    if (registrado) Barra();
                }, token, painel => painel.ConfigurarCheckpointDinamico(piloto, id, "normal", token));
                if (!registrado) throw new InvalidOperationException("Exercício terminou sem resultado: " + id);
            }, acoes, token, cursor, async id =>
            {
                if (id == piloto.EtapaRevisao)
                {
                    await piloto.ContinuarTrilha(token);
                    return;
                }
                if ((string)piloto.Estado?["snapshot"]?["cursor"] == id)
                    await piloto.Registrar(new JObject { ["kind"] = "advance", ["step_id"] = id }, token);
                if (id == FimRecepcao)
                    await piloto.SalvarManual(token, reprocessarPendente: false);
            }, pararDepois: id => id == FimRecepcao);
        }
        catch (Exception erro) when (!retomada && erro is not OperationCanceledException)
        {
            CheckpointJogo.DiagnosticarFalha("College dynamic pilot", erro, ator.Npc);
            throw new OperationCanceledException("Atendimento interrompido.", erro);
        }
        finally
        {
            if (documento != null)
            {
                documento.ConsultaConfirmada -= RegistrarConsulta;
                documento.ResetarVisita(visita);
            }
            if (ator.Npc != null && sessao.Permite(MissoesCollege.Cenario, visita) && CheckpointJogo.Instance == null)
            {
                ator.Limpar();
                if (ator.Modal != null) ator.Modal.Fechar();
                GameProgress.EstaEmDialogo = false;
                ator.Liberar();
            }
        }
    }
}
#endif

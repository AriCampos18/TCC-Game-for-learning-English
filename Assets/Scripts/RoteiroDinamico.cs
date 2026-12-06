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

    private static readonly Dictionary<string, (string Id, string Tipo, string Texto, string Ponto, int Ordem)[]> PerfisRestaurant = new()
    {
        ["A1"] = new (string, string, string, string, int)[]
        {
            ("restaurant.arrive", "action", null, null, 0),
            ("restaurant.line.restaurant_waiter_npc.1", "line", "Here is the menu.", null, 0),
            ("restaurant.line.restaurant_waiter_npc.2", "line", "Are you ready to order?", null, 0),
            ("exercise.restaurant_waiter_npc.meal_order.1", "exercise", null, "meal_order", 1),
            ("restaurant.event.restaurant_waiter_npc.meal_order.1", "action", null, null, 0),
            ("restaurant.line.restaurant_waiter_npc.3", "line", "Anything to drink?", null, 0),
            ("exercise.restaurant_waiter_npc.drink_order.1", "exercise", null, "drink_order", 1),
            ("restaurant.event.restaurant_waiter_npc.drink_order.1", "action", null, null, 0),
            ("restaurant.line.restaurant_waiter_npc.4", "line", "OK. Your order will be ready in about fifteen minutes.", null, 0),
            ("restaurant.meal.counter", "action", null, null, 0),
            ("restaurant.meal.prepare", "action", null, null, 0),
            ("restaurant.meal.deliver", "action", null, null, 0),
            ("restaurant.meal.eat", "action", null, null, 0),
            ("restaurant.line.restaurant_waiter_npc.5", "line", "How can I help you?", null, 0),
            ("exercise.restaurant_waiter_npc.takeaway.1", "exercise", null, "takeaway", 1),
            ("restaurant.event.restaurant_waiter_npc.takeaway.1", "action", null, null, 0),
            ("restaurant.line.restaurant_waiter_npc.6", "line", "Of course", null, 0),
            ("restaurant.takeaway.counter", "action", null, null, 0),
            ("restaurant.takeaway.prepare", "action", null, null, 0),
            ("restaurant.takeaway.deliver", "action", null, null, 0),
            ("restaurant.line.restaurant_waiter_npc.7", "line", "Here it is", null, 0),
            ("exercise.restaurant_waiter_npc.bill_request.1", "exercise", null, "bill_request", 1),
            ("restaurant.event.restaurant_waiter_npc.bill_request.1", "action", null, null, 0),
            ("restaurant.line.restaurant_waiter_npc.8", "line", "Sure. The bill is 30 dollars. Cash or card?", null, 0),
            ("exercise.restaurant_waiter_npc.payment.1", "exercise", null, "payment", 1),
            ("restaurant.event.restaurant_waiter_npc.payment.1", "action", null, null, 0),
            ("exercise.restaurant_waiter_npc.farewell.1", "exercise", null, "farewell", 1),
            ("restaurant.event.restaurant_waiter_npc.farewell.1", "action", null, null, 0),
            ("exercise.restaurant_waiter_npc.restaurant_vocabulary.1", "exercise", null, "restaurant_vocabulary", 1),
            ("restaurant.review", "action", null, null, 0),
        },
        ["A1-A2"] = new (string, string, string, string, int)[]
        {
            ("restaurant.arrive", "action", null, null, 0),
            ("restaurant.line.restaurant_waiter_npc.1", "line", "Here is the menu. You can take your time.", null, 0),
            ("restaurant.line.restaurant_waiter_npc.2", "line", "Are you ready to order?", null, 0),
            ("exercise.restaurant_waiter_npc.meal_order.1", "exercise", null, "meal_order", 1),
            ("restaurant.event.restaurant_waiter_npc.meal_order.1", "action", null, null, 0),
            ("restaurant.line.restaurant_waiter_npc.3", "line", "Would you like something to drink?", null, 0),
            ("exercise.restaurant_waiter_npc.drink_order.1", "exercise", null, "drink_order", 1),
            ("restaurant.event.restaurant_waiter_npc.drink_order.1", "action", null, null, 0),
            ("restaurant.line.restaurant_waiter_npc.4", "line", "Your hamburger and orange juice will be ready in about fifteen minutes.", null, 0),
            ("restaurant.meal.counter", "action", null, null, 0),
            ("restaurant.meal.prepare", "action", null, null, 0),
            ("restaurant.meal.deliver", "action", null, null, 0),
            ("restaurant.meal.eat", "action", null, null, 0),
            ("restaurant.line.restaurant_waiter_npc.5", "line", "How is your meal? Is everything okay?", null, 0),
            ("exercise.restaurant_waiter_npc.takeaway.1", "exercise", null, "takeaway", 1),
            ("restaurant.event.restaurant_waiter_npc.takeaway.1", "action", null, null, 0),
            ("restaurant.line.restaurant_waiter_npc.6", "line", "Of course. I can bring you a container.", null, 0),
            ("restaurant.takeaway.counter", "action", null, null, 0),
            ("restaurant.takeaway.prepare", "action", null, null, 0),
            ("restaurant.takeaway.deliver", "action", null, null, 0),
            ("restaurant.line.restaurant_waiter_npc.7", "line", "Here is your food to go.", null, 0),
            ("exercise.restaurant_waiter_npc.bill_request.1", "exercise", null, "bill_request", 1),
            ("restaurant.event.restaurant_waiter_npc.bill_request.1", "action", null, null, 0),
            ("restaurant.line.restaurant_waiter_npc.8", "line", "Your bill is 35 dollars. Would you like to pay by card or cash?", null, 0),
            ("exercise.restaurant_waiter_npc.payment.1", "exercise", null, "payment", 1),
            ("restaurant.event.restaurant_waiter_npc.payment.1", "action", null, null, 0),
            ("restaurant.line.restaurant_waiter_npc.9", "line", "Thank you for coming. Have a great day!", null, 0),
            ("exercise.restaurant_waiter_npc.farewell.1", "exercise", null, "farewell", 1),
            ("restaurant.event.restaurant_waiter_npc.farewell.1", "action", null, null, 0),
            ("exercise.restaurant_waiter_npc.restaurant_vocabulary.1", "exercise", null, "restaurant_vocabulary", 1),
            ("restaurant.review", "action", null, null, 0),
        },
        ["A2"] = new (string, string, string, string, int)[]
        {
            ("restaurant.arrive", "action", null, null, 0),
            ("restaurant.line.restaurant_waiter_npc.1", "line", "Here is the menu. Take your time.", null, 0),
            ("restaurant.line.restaurant_waiter_npc.2", "line", "Are you ready to order?", null, 0),
            ("exercise.restaurant_waiter_npc.meal_order.1", "exercise", null, "meal_order", 1),
            ("restaurant.event.restaurant_waiter_npc.meal_order.1", "action", null, null, 0),
            ("restaurant.line.restaurant_waiter_npc.3", "line", "Your order will be ready in about twenty minutes.", null, 0),
            ("exercise.restaurant_waiter_npc.preparation_time.1", "exercise", null, "preparation_time", 1),
            ("restaurant.event.restaurant_waiter_npc.preparation_time.1", "action", null, null, 0),
            ("restaurant.meal.counter", "action", null, null, 0),
            ("restaurant.meal.prepare", "action", null, null, 0),
            ("restaurant.meal.deliver", "action", null, null, 0),
            ("restaurant.line.restaurant_waiter_npc.4", "line", "Here is your hamburger and orange juice", null, 0),
            ("restaurant.meal.eat", "action", null, null, 0),
            ("restaurant.line.restaurant_waiter_npc.5", "line", "Is everything okay with your meal?", null, 0),
            ("exercise.restaurant_waiter_npc.takeaway.1", "exercise", null, "takeaway", 1),
            ("restaurant.event.restaurant_waiter_npc.takeaway.1", "action", null, null, 0),
            ("restaurant.line.restaurant_waiter_npc.6", "line", "Of course. I'll bring it right away.", null, 0),
            ("restaurant.takeaway.counter", "action", null, null, 0),
            ("restaurant.takeaway.prepare", "action", null, null, 0),
            ("restaurant.takeaway.deliver", "action", null, null, 0),
            ("exercise.restaurant_waiter_npc.bill_request.1", "exercise", null, "bill_request", 1),
            ("restaurant.event.restaurant_waiter_npc.bill_request.1", "action", null, null, 0),
            ("restaurant.line.restaurant_waiter_npc.7", "line", "Sure. Your bill is $43. Would you like to pay by card or cash?", null, 0),
            ("exercise.restaurant_waiter_npc.payment.1", "exercise", null, "payment", 1),
            ("restaurant.event.restaurant_waiter_npc.payment.1", "action", null, null, 0),
            ("exercise.restaurant_waiter_npc.restaurant_vocabulary.1", "exercise", null, "restaurant_vocabulary", 1),
            ("restaurant.review", "action", null, null, 0),
        },
        ["A2-B1"] = new (string, string, string, string, int)[]
        {
            ("restaurant.arrive", "action", null, null, 0),
            ("restaurant.line.restaurant_waiter_npc.0", "line", "{{greeting}} Welcome to our restaurant. Here is the menu.", null, 0),
            ("exercise.restaurant_waiter_npc.menu_details.1", "exercise", null, "menu_details", 1),
            ("restaurant.event.restaurant_waiter_npc.menu_details.1", "action", null, null, 0),
            ("restaurant.line.restaurant_waiter_npc.1", "line", "Our hamburger is very popular. It comes with cheese, lettuce, tomato, and fries.", null, 0),
            ("exercise.restaurant_waiter_npc.meal_order.1", "exercise", null, "meal_order", 1),
            ("restaurant.line.restaurant_waiter_npc.2", "line", "Is there anything else you would like to order?", null, 0),
            ("exercise.restaurant_waiter_npc.order_closing.1", "exercise", null, "order_closing", 1),
            ("restaurant.event.restaurant_waiter_npc.order_closing.1", "action", null, null, 0),
            ("restaurant.line.restaurant_waiter_npc.3", "line", "Your order should be ready in about twenty minutes.", null, 0),
            ("restaurant.event.restaurant_waiter_npc.meal_order.1", "action", null, null, 0),
            ("restaurant.customer.counter", "action", null, null, 0),
            ("restaurant.table.stand", "action", null, null, 0),
            ("restaurant.customer.start", "action", null, null, 0),
            ("restaurant.line.restaurant_client.0", "line", "Hi! Is this your first time at this restaurant?", null, 0),
            ("exercise.restaurant_client.first_visit.1", "exercise", null, "first_visit", 1),
            ("restaurant.line.restaurant_client.1", "line", "Have you tried the hamburger here before?", null, 0),
            ("exercise.restaurant_client.menu_experience.1", "exercise", null, "menu_experience", 1),
            ("restaurant.line.restaurant_client.2", "line", "I come here quite often. The hamburgers are really good, and the portions are quite large.", null, 0),
            ("exercise.restaurant_client.meal_comment.1", "exercise", null, "meal_comment", 1),
            ("restaurant.line.restaurant_client.3", "line", "For sure! The fries are delicious, too.", null, 0),
            ("restaurant.customer.finished", "action", null, null, 0),
            ("restaurant.table.return", "action", null, null, 0),
            ("restaurant.meal.counter", "action", null, null, 0),
            ("restaurant.meal.prepare", "action", null, null, 0),
            ("restaurant.meal.deliver", "action", null, null, 0),
            ("restaurant.meal.eat", "action", null, null, 0),
            ("restaurant.line.restaurant_waiter_npc.4", "line", "How was your meal? Was everything to your liking?", null, 0),
            ("exercise.restaurant_waiter_npc.takeaway.1", "exercise", null, "takeaway", 1),
            ("restaurant.event.restaurant_waiter_npc.takeaway.1", "action", null, null, 0),
            ("restaurant.line.restaurant_waiter_npc.5", "line", "Certainly. I can pack the remaining food for you.", null, 0),
            ("restaurant.takeaway.counter", "action", null, null, 0),
            ("restaurant.takeaway.prepare", "action", null, null, 0),
            ("restaurant.takeaway.deliver", "action", null, null, 0),
            ("restaurant.line.restaurant_waiter_npc.6", "line", "Here is your order. I hope you enjoy it later!", null, 0),
            ("exercise.restaurant_waiter_npc.bill_request.1", "exercise", null, "bill_request", 1),
            ("restaurant.event.restaurant_waiter_npc.bill_request.1", "action", null, null, 0),
            ("restaurant.line.restaurant_waiter_npc.7", "line", "Your bill is R$42. Would you prefer to pay by card or in cash?", null, 0),
            ("exercise.restaurant_waiter_npc.payment.1", "exercise", null, "payment", 1),
            ("restaurant.event.restaurant_waiter_npc.payment.1", "action", null, null, 0),
            ("restaurant.line.restaurant_waiter_npc.8", "line", "Here is your receipt. Thank you for visiting us!", null, 0),
            ("exercise.restaurant_waiter_npc.restaurant_vocabulary.1", "exercise", null, "restaurant_vocabulary", 1),
            ("restaurant.review", "action", null, null, 0),
        },
        ["B1"] = new (string, string, string, string, int)[]
        {
            ("restaurant.arrive", "action", null, null, 0),
            ("restaurant.line.restaurant_waiter_npc.0", "line", "{{greeting}}. Welcome. Here is the menu. Let me know when you're ready to order.", null, 0),
            ("exercise.restaurant_waiter_npc.menu_details.1", "exercise", null, "menu_details", 1),
            ("restaurant.event.restaurant_waiter_npc.menu_details.1", "action", null, null, 0),
            ("restaurant.line.restaurant_waiter_npc.1", "line", "It comes with a beef patty, cheese, lettuce, tomato, and onion. You can also add bacon for 5 dollars.", null, 0),
            ("exercise.restaurant_waiter_npc.menu_details.2", "exercise", null, "menu_details", 2),
            ("restaurant.event.restaurant_waiter_npc.menu_details.2", "action", null, null, 0),
            ("restaurant.line.restaurant_waiter_npc.2", "line", "The hamburger is our best-seller. Most customers love it.", null, 0),
            ("exercise.restaurant_waiter_npc.meal_order.1", "exercise", null, "meal_order", 1),
            ("restaurant.event.restaurant_waiter_npc.meal_order.1", "action", null, null, 0),
            ("restaurant.line.restaurant_waiter_npc.3", "line", "Anything else?", null, 0),
            ("exercise.restaurant_waiter_npc.order_closing.1", "exercise", null, "order_closing", 1),
            ("restaurant.event.restaurant_waiter_npc.order_closing.1", "action", null, null, 0),
            ("restaurant.line.restaurant_waiter_npc.4", "line", "Your order should be ready in about ten minutes. I'll bring it to you as soon as it's ready.", null, 0),
            ("exercise.restaurant_waiter_npc.preparation_time.1", "exercise", null, "preparation_time", 1),
            ("restaurant.event.restaurant_waiter_npc.preparation_time.1", "action", null, null, 0),
            ("restaurant.customer.counter", "action", null, null, 0),
            ("restaurant.table.stand", "action", null, null, 0),
            ("restaurant.customer.start", "action", null, null, 0),
            ("restaurant.line.restaurant_client.0", "line", "Hi. Is this your first time here?", null, 0),
            ("exercise.restaurant_client.first_visit.1", "exercise", null, "first_visit", 1),
            ("restaurant.line.restaurant_client.1", "line", "Have you tried the food here before?", null, 0),
            ("exercise.restaurant_client.menu_experience.1", "exercise", null, "menu_experience", 1),
            ("restaurant.line.restaurant_client.2", "line", "I come here almost every week. I really like the burgers, and the portions are generous, too.", null, 0),
            ("exercise.restaurant_client.meal_comment.1", "exercise", null, "meal_comment", 1),
            ("restaurant.line.restaurant_client.3", "line", "Yes, it’s delicious. The fries are great, too.", null, 0),
            ("restaurant.customer.finished", "action", null, null, 0),
            ("restaurant.table.return", "action", null, null, 0),
            ("restaurant.meal.counter", "action", null, null, 0),
            ("restaurant.meal.prepare", "action", null, null, 0),
            ("restaurant.meal.deliver", "action", null, null, 0),
            ("restaurant.meal.eat", "action", null, null, 0),
            ("restaurant.line.restaurant_waiter_npc.5", "line", "How was everything? Did you enjoy your meal?", null, 0),
            ("exercise.restaurant_waiter_npc.takeaway.1", "exercise", null, "takeaway", 1),
            ("restaurant.event.restaurant_waiter_npc.takeaway.1", "action", null, null, 0),
            ("restaurant.line.restaurant_waiter_npc.6", "line", "Certainly. I'll be right back.", null, 0),
            ("restaurant.takeaway.counter", "action", null, null, 0),
            ("restaurant.takeaway.prepare", "action", null, null, 0),
            ("restaurant.takeaway.deliver", "action", null, null, 0),
            ("restaurant.line.restaurant_waiter_npc.7", "line", "Here is the bag with your food.", null, 0),
            ("exercise.restaurant_waiter_npc.bill_request.1", "exercise", null, "bill_request", 1),
            ("restaurant.event.restaurant_waiter_npc.bill_request.1", "action", null, null, 0),
            ("restaurant.line.restaurant_waiter_npc.8", "line", "Your bill is R$42. Would you like to pay by card or cash?", null, 0),
            ("exercise.restaurant_waiter_npc.payment.1", "exercise", null, "payment", 1),
            ("restaurant.event.restaurant_waiter_npc.payment.1", "action", null, null, 0),
            ("restaurant.line.restaurant_waiter_npc.9", "line", "Thank you very much. Would you like a receipt?", null, 0),
            ("exercise.restaurant_waiter_npc.farewell.1", "exercise", null, "farewell", 1),
            ("restaurant.event.restaurant_waiter_npc.farewell.1", "action", null, null, 0),
            ("exercise.restaurant_waiter_npc.restaurant_vocabulary.1", "exercise", null, "restaurant_vocabulary", 1),
            ("restaurant.review", "action", null, null, 0),
        },
    };

    private static readonly Dictionary<string, (string Id, string Tipo, string Texto, string Ponto, int Ordem)[]> PerfisMarket = new()
    {
        ["A1"] = new (string, string, string, string, int)[]
        {
            ("market.shop", "action", null, null, 0),
            ("market.bakery.start", "action", null, null, 0),
            ("market.bakery.line.0", "line", "Hello. What are you looking for?", null, 0),
            ("exercise.bakery_npc.initial_order.1", "exercise", null, "initial_order", 1),
            ("market.bakery.line.1", "line", "Do you want anything to drink?", null, 0),
            ("exercise.bakery_npc.product_selection.1", "exercise", null, "product_selection", 1),
            ("market.bakery.pickup.breadLoaf", "action", null, null, 0),
            ("market.bakery.line.2", "line", "Do you want anything else?", null, 0),
            ("exercise.bakery_npc.anything_else_response.1", "exercise", null, "anything_else_response", 1),
            ("exercise.bakery_npc.anything_else_response.2", "exercise", null, "anything_else_response", 2),
            ("market.bakery.line.3", "line", "We have chicken sandwiches and chocolate cake.", null, 0),
            ("market.bakery.pickup.cake", "action", null, null, 0),
            ("market.bakery.pickup.sandwich", "action", null, null, 0),
            ("market.bakery.line.4", "line", "Here is your order", null, 0),
            ("exercise.bakery_npc.order_completion.1", "exercise", null, "order_completion", 1),
            ("market.bakery.finished", "action", null, null, 0),
            ("market.shelf.start", "action", null, null, 0),
            ("market.shelf.line.0", "line", "Hi. Are you looking for anything today?", null, 0),
            ("exercise.shelf_npc.product_location.1", "exercise", null, "product_location", 1),
            ("market.shelf.line.1", "line", "Follow me.", null, 0),
            ("market.shelf.route.1", "action", null, null, 0),
            ("market.shelf.line.2", "line", "The milk is here. Do you need anything else?", null, 0),
            ("exercise.shelf_npc.additional_product.1", "exercise", null, "additional_product", 1),
            ("market.shelf.line.3", "line", "Sure, I will show you", null, 0),
            ("market.shelf.route.2", "action", null, null, 0),
            ("market.shelf.line.4", "line", "The fruits are here.", null, 0),
            ("exercise.shelf_npc.additional_product.2", "exercise", null, "additional_product", 2),
            ("market.shelf.line.5", "line", "Yes, we have vegetables too. Can I do anything else for you?", null, 0),
            ("exercise.shelf_npc.shopping_complete.1", "exercise", null, "shopping_complete", 1),
            ("market.shelf.release", "action", null, null, 0),
            ("market.shelf.finished", "action", null, null, 0),
            ("market.cashier.start", "action", null, null, 0),
            ("market.cashier.counter", "action", null, null, 0),
            ("market.cashier.line.0", "line", "{{greeting}}", null, 0),
            ("exercise.cashier_npc.greeting.1", "exercise", null, "greeting", 1),
            ("market.cashier.line.1", "line", "Do you want anything else?", null, 0),
            ("exercise.cashier_npc.additional_item.1", "exercise", null, "additional_item", 1),
            ("market.cashier.chocolate", "action", null, null, 0),
            ("market.cashier.line.2", "line", "Here is your chocolate. The total is ten dollars.", null, 0),
            ("exercise.cashier_npc.purchase_total.1", "exercise", null, "purchase_total", 1),
            ("market.cashier.line.3", "line", "What are you paying with today?", null, 0),
            ("exercise.cashier_npc.payment_method.1", "exercise", null, "payment_method", 1),
            ("market.cashier.finished", "action", null, null, 0),
            ("market.exit", "action", null, null, 0),
            ("exercise.cashier_npc.checkout_vocabulary.1", "exercise", null, "checkout_vocabulary", 1),
            ("market.review", "action", null, null, 0),
        },
        ["A1-A2"] = new (string, string, string, string, int)[]
        {
            ("market.shop", "action", null, null, 0),
            ("market.bakery.start", "action", null, null, 0),
            ("market.bakery.line.0", "line", "Hello! Welcome to the bakery. What would you like today?", null, 0),
            ("exercise.bakery_npc.initial_order.1", "exercise", null, "initial_order", 1),
            ("market.bakery.line.1", "line", "Of course! We have fresh bread, chicken sandwiches and chocolate cake.", null, 0),
            ("market.bakery.line.2", "line", "Would you like something to drink with your order?", null, 0),
            ("market.bakery.line.3", "line", "We have orange juice and water. Which one would you prefer?", null, 0),
            ("exercise.bakery_npc.product_selection.1", "exercise", null, "product_selection", 1),
            ("exercise.bakery_npc.product_selection.2", "exercise", null, "product_selection", 2),
            ("market.bakery.line.4", "line", "Great choice! Would you like anything else?", null, 0),
            ("exercise.bakery_npc.additional_item_request.1", "exercise", null, "additional_item_request", 1),
            ("market.bakery.line.5", "line", "Certainly! I'll get the cake and sandwich for you.", null, 0),
            ("market.bakery.pickup.cake", "action", null, null, 0),
            ("market.bakery.pickup.sandwich", "action", null, null, 0),
            ("market.bakery.line.6", "line", "Here is your order. Is there anything else you need?", null, 0),
            ("exercise.bakery_npc.anything_else_response.1", "exercise", null, "anything_else_response", 1),
            ("market.bakery.finished", "action", null, null, 0),
            ("market.shelf.start", "action", null, null, 0),
            ("market.shelf.line.0", "line", "Hi! Are you looking for something specific today?", null, 0),
            ("exercise.shelf_npc.shopping_request.1", "exercise", null, "shopping_request", 1),
            ("market.shelf.line.1", "line", "Of course! What products do you need?", null, 0),
            ("exercise.shelf_npc.product_location.1", "exercise", null, "product_location", 1),
            ("market.shelf.line.2", "line", "Sure, follow me. I'll show you where the milk is.", null, 0),
            ("market.shelf.route.1", "action", null, null, 0),
            ("market.shelf.line.3", "line", "Here it is. We also have different types of milk. Do you usually buy this one?", null, 0),
            ("exercise.shelf_npc.milk_preference.1", "exercise", null, "milk_preference", 1),
            ("market.shelf.line.4", "line", "I can show you the cereal aisle too. It's just around the corner.", null, 0),
            ("exercise.shelf_npc.cereal_preference.1", "exercise", null, "cereal_preference", 1),
            ("market.shelf.line.5", "line", "Here are the cereals. Some brands are on sale today. Would you like to check them out?", null, 0),
            ("exercise.shelf_npc.discounts.1", "exercise", null, "discounts", 1),
            ("market.shelf.route.2", "action", null, null, 0),
            ("market.shelf.line.6", "line", "The snacks are in the next aisle. Do you need anything else?", null, 0),
            ("exercise.shelf_npc.shopping_complete.1", "exercise", null, "shopping_complete", 1),
            ("market.shelf.line.7", "line", "Of course! Let me know if you need more help. Happy shopping!", null, 0),
            ("market.shelf.release", "action", null, null, 0),
            ("market.shelf.finished", "action", null, null, 0),
            ("market.cashier.start", "action", null, null, 0),
            ("market.cashier.counter", "action", null, null, 0),
            ("market.cashier.line.0", "line", "{{greeting}} Did you find everything you needed?", null, 0),
            ("exercise.cashier_npc.greeting.1", "exercise", null, "greeting", 1),
            ("market.cashier.line.1", "line", "Your total is twelve dollars and seventy-five cents.", null, 0),
            ("exercise.cashier_npc.purchase_total.1", "exercise", null, "purchase_total", 1),
            ("exercise.cashier_npc.purchase_total.2", "exercise", null, "purchase_total", 2),
            ("market.cashier.line.2", "line", "Would you like a bag for your groceries?", null, 0),
            ("exercise.cashier_npc.bag_choice.1", "exercise", null, "bag_choice", 1),
            ("market.cashier.line.3", "line", "How would you like to pay: cash or card?", null, 0),
            ("exercise.cashier_npc.payment_method.1", "exercise", null, "payment_method", 1),
            ("market.cashier.line.4", "line", "Would you like a printed receipt?", null, 0),
            ("exercise.cashier_npc.receipt_choice.1", "exercise", null, "receipt_choice", 1),
            ("market.cashier.finished", "action", null, null, 0),
            ("market.exit", "action", null, null, 0),
            ("exercise.cashier_npc.checkout_vocabulary.1", "exercise", null, "checkout_vocabulary", 1),
            ("market.review", "action", null, null, 0),
        },
        ["A2"] = new (string, string, string, string, int)[]
        {
            ("market.shop", "action", null, null, 0),
            ("market.bakery.start", "action", null, null, 0),
            ("market.bakery.line.0", "line", "Hello! What are you looking for in the bakery section?", null, 0),
            ("exercise.bakery_npc.initial_order.1", "exercise", null, "initial_order", 1),
            ("market.bakery.line.1", "line", "Yes, we do. Which sandwich would you like, and would you like some juice too?", null, 0),
            ("exercise.bakery_npc.product_selection.1", "exercise", null, "product_selection", 1),
            ("market.bakery.line.2", "line", "Can I help you with anything else, or do you already have everything you need?", null, 0),
            ("exercise.bakery_npc.anything_else_response.1", "exercise", null, "anything_else_response", 1),
            ("market.bakery.pickup.sandwich", "action", null, null, 0),
            ("market.bakery.pickup.sourdough", "action", null, null, 0),
            ("market.bakery.line.3", "line", "Here is your order.", null, 0),
            ("exercise.bakery_npc.order_completion.1", "exercise", null, "order_completion", 1),
            ("market.bakery.finished", "action", null, null, 0),
            ("market.shelf.start", "action", null, null, 0),
            ("market.shelf.line.0", "line", "Hi! What are you looking for in the supermarket today?", null, 0),
            ("exercise.shelf_npc.product_location.1", "exercise", null, "product_location", 1),
            ("market.shelf.line.1", "line", "Sure. Follow me, please.", null, 0),
            ("market.shelf.route.1", "action", null, null, 0),
            ("market.shelf.line.2", "line", "The milk is on this shelf, and the cereal is over there. Do you need anything else?", null, 0),
            ("exercise.shelf_npc.additional_product.1", "exercise", null, "additional_product", 1),
            ("exercise.shelf_npc.discounts.1", "exercise", null, "discounts", 1),
            ("market.shelf.line.3", "line", "There are special discounts today. Do you often buy snacks from this aisle, or do you prefer the one near the bakery?", null, 0),
            ("exercise.shelf_npc.snack_preference.1", "exercise", null, "snack_preference", 1),
            ("market.shelf.route.2", "action", null, null, 0),
            ("market.shelf.line.4", "line", "The snacks are here. Can I help you find anything else, or do you already have everything?", null, 0),
            ("exercise.shelf_npc.shopping_complete.1", "exercise", null, "shopping_complete", 1),
            ("market.shelf.release", "action", null, null, 0),
            ("market.shelf.finished", "action", null, null, 0),
            ("market.cashier.start", "action", null, null, 0),
            ("market.cashier.counter", "action", null, null, 0),
            ("market.cashier.line.0", "line", "{{greeting}}", null, 0),
            ("exercise.cashier_npc.greeting.1", "exercise", null, "greeting", 1),
            ("market.cashier.line.1", "line", "Your total is fourteen dollars and fifty cents.", null, 0),
            ("exercise.cashier_npc.purchase_total.1", "exercise", null, "purchase_total", 1),
            ("exercise.cashier_npc.purchase_total.2", "exercise", null, "purchase_total", 2),
            ("market.cashier.line.2", "line", "Do you usually bring your own bags, or do you need some today?", null, 0),
            ("exercise.cashier_npc.bag_choice.1", "exercise", null, "bag_choice", 1),
            ("market.cashier.line.3", "line", "Can I help you with anything else, or do you already have everything you need?", null, 0),
            ("market.cashier.line.4", "line", "How are you paying today: cash or card?", null, 0),
            ("exercise.cashier_npc.payment_method.1", "exercise", null, "payment_method", 1),
            ("market.cashier.finished", "action", null, null, 0),
            ("market.exit", "action", null, null, 0),
            ("exercise.cashier_npc.checkout_vocabulary.1", "exercise", null, "checkout_vocabulary", 1),
            ("market.review", "action", null, null, 0),
        },
        ["A2-B1"] = new (string, string, string, string, int)[]
        {
            ("market.shop", "action", null, null, 0),
            ("market.bakery.start", "action", null, null, 0),
            ("market.bakery.line.0", "line", "Hello! Are you looking for something to eat, or would you like me to recommend some of our products?", null, 0),
            ("exercise.bakery_npc.initial_order.1", "exercise", null, "initial_order", 1),
            ("market.bakery.line.1", "line", "We have freshly baked chocolate croissants, cheese sandwiches and sourdough bread today.", null, 0),
            ("exercise.bakery_npc.product_comprehension.1", "exercise", null, "product_comprehension", 1),
            ("market.bakery.line.2", "line", "The croissants are especially popular in the morning. Would you like to know more about the sandwiches as well?", null, 0),
            ("exercise.bakery_npc.sandwich_details.1", "exercise", null, "sandwich_details", 1),
            ("exercise.bakery_npc.sandwich_details.2", "exercise", null, "sandwich_details", 2),
            ("market.bakery.line.3", "line", "The chicken sandwich comes with lettuce and tomato. We also have a cheese sandwich if you prefer a vegetarian option.", null, 0),
            ("exercise.bakery_npc.dietary_preference.1", "exercise", null, "dietary_preference", 1),
            ("market.bakery.line.4", "line", "Would you like to have a drink with your order?", null, 0),
            ("market.bakery.line.5", "line", "We have fresh orange juice and bottled water. The juice is made here every morning.", null, 0),
            ("exercise.bakery_npc.additional_item_request.1", "exercise", null, "additional_item_request", 1),
            ("market.bakery.pickup.sandwich", "action", null, null, 0),
            ("market.bakery.pickup.sourdough", "action", null, null, 0),
            ("market.bakery.line.6", "line", "Would you like anything else?", null, 0),
            ("exercise.bakery_npc.anything_else_response.1", "exercise", null, "anything_else_response", 1),
            ("exercise.bakery_npc.order_completion.1", "exercise", null, "order_completion", 1),
            ("market.bakery.line.7", "line", "Certainly. I'll prepare your order now.", null, 0),
            ("market.bakery.line.8", "line", "Here you are. I hope you enjoy everything!", null, 0),
            ("market.bakery.finished", "action", null, null, 0),
            ("market.shelf.start", "action", null, null, 0),
            ("market.shelf.line.0", "line", "Hi! Are you looking for anything in particular, or would you like some recommendations?", null, 0),
            ("exercise.shelf_npc.shopping_request.1", "exercise", null, "shopping_request", 1),
            ("market.shelf.line.1", "line", "Follow me, please. I'll show you where the dairy products are.", null, 0),
            ("market.shelf.route.1", "action", null, null, 0),
            ("market.shelf.line.2", "line", "Here is the milk section. We have whole, semi-skimmed, and lactose-free options. Do you have a preference?", null, 0),
            ("exercise.shelf_npc.milk_preference.1", "exercise", null, "milk_preference", 1),
            ("market.shelf.line.3", "line", "The cereal aisle is just ahead. Some brands are currently discounted.", null, 0),
            ("exercise.shelf_npc.discounts.1", "exercise", null, "discounts", 1),
            ("exercise.shelf_npc.cereal_preference.1", "exercise", null, "cereal_preference", 1),
            ("market.shelf.line.4", "line", "This brand is quite popular, especially because it contains less sugar than some of the alternatives.", null, 0),
            ("exercise.shelf_npc.cereal_preference.2", "exercise", null, "cereal_preference", 2),
            ("market.shelf.line.5", "line", "We also have a promotion on snacks in the next aisle. Would you like to take a look?", null, 0),
            ("market.shelf.route.2", "action", null, null, 0),
            ("market.shelf.line.6", "line", "Here are the available options. Some products have a discount when you buy more than one.", null, 0),
            ("exercise.shelf_npc.discounts.2", "exercise", null, "discounts", 2),
            ("exercise.shelf_npc.discounts.3", "exercise", null, "discounts", 3),
            ("market.shelf.line.7", "line", "Is there anything else you would like me to help you find?", null, 0),
            ("exercise.shelf_npc.shopping_complete.1", "exercise", null, "shopping_complete", 1),
            ("market.shelf.line.8", "line", "You're welcome! Enjoy your shopping.", null, 0),
            ("market.shelf.release", "action", null, null, 0),
            ("market.shelf.finished", "action", null, null, 0),
            ("market.cashier.start", "action", null, null, 0),
            ("market.cashier.counter", "action", null, null, 0),
            ("market.cashier.line.0", "line", "{{greeting}} Did you manage to find everything you were looking for today?", null, 0),
            ("exercise.cashier_npc.greeting.1", "exercise", null, "greeting", 1),
            ("market.cashier.line.1", "line", "Your total comes to eighteen dollars and forty cents.", null, 0),
            ("exercise.cashier_npc.purchase_total.1", "exercise", null, "purchase_total", 1),
            ("exercise.cashier_npc.purchase_total.2", "exercise", null, "purchase_total", 2),
            ("market.cashier.line.2", "line", "Would you like to use one of our reusable bags, or have you brought your own?", null, 0),
            ("exercise.cashier_npc.bag_choice.1", "exercise", null, "bag_choice", 1),
            ("market.cashier.line.3", "line", "We also have paper bags available if you prefer.", null, 0),
            ("market.cashier.line.4", "line", "Which payment method would you like to use?", null, 0),
            ("market.cashier.line.5", "line", "Would you like a printed receipt, or would you prefer a digital one?", null, 0),
            ("exercise.cashier_npc.payment_and_receipt.1", "exercise", null, "payment_and_receipt", 1),
            ("market.cashier.finished", "action", null, null, 0),
            ("market.exit", "action", null, null, 0),
            ("exercise.cashier_npc.checkout_vocabulary.1", "exercise", null, "checkout_vocabulary", 1),
            ("market.review", "action", null, null, 0),
        },
        ["B1"] = new (string, string, string, string, int)[]
        {
            ("market.shop", "action", null, null, 0),
            ("market.bakery.start", "action", null, null, 0),
            ("market.bakery.line.0", "line", "Hello! What are you looking for today, and would you like me to recommend something popular as well?", null, 0),
            ("exercise.bakery_npc.initial_order.1", "exercise", null, "initial_order", 1),
            ("market.bakery.line.1", "line", "Yes, there are still a few chocolate croissants and some cheese sandwiches available.", null, 0),
            ("exercise.bakery_npc.product_selection.1", "exercise", null, "product_selection", 1),
            ("market.bakery.pickup.sandwich", "action", null, null, 0),
            ("market.bakery.pickup.sourdough", "action", null, null, 0),
            ("market.bakery.line.2", "line", "Here is your order. Enjoy your food.", null, 0),
            ("exercise.bakery_npc.order_completion.1", "exercise", null, "order_completion", 1),
            ("market.bakery.finished", "action", null, null, 0),
            ("market.shelf.start", "action", null, null, 0),
            ("market.shelf.line.0", "line", "Hi! What are you searching for today, and would you like me to show you where the products are?", null, 0),
            ("exercise.shelf_npc.discounts.1", "exercise", null, "discounts", 1),
            ("market.shelf.line.1", "line", "Yes, there are still some discounts available on pizzas and vegetables.", null, 0),
            ("exercise.shelf_npc.shopping_request.1", "exercise", null, "shopping_request", 1),
            ("market.shelf.line.2", "line", "Of course, follow me, and I'll show you where they are.", null, 0),
            ("market.shelf.route.1", "action", null, null, 0),
            ("market.shelf.line.3", "line", "The soda is on this shelf and the vegetables are right in front of it. Can I help you find anything else, or have you already picked up everything you needed today?", null, 0),
            ("exercise.shelf_npc.shopping_complete.1", "exercise", null, "shopping_complete", 1),
            ("market.shelf.line.4", "line", "Enjoy the discounts. Happy shopping!", null, 0),
            ("market.shelf.release", "action", null, null, 0),
            ("market.shelf.finished", "action", null, null, 0),
            ("market.cashier.start", "action", null, null, 0),
            ("market.cashier.counter", "action", null, null, 0),
            ("market.cashier.line.0", "line", "{{greeting}} Did you find everything you were looking for today?", null, 0),
            ("exercise.cashier_npc.greeting.1", "exercise", null, "greeting", 1),
            ("market.cashier.line.1", "line", "Your total is sixteen dollars and seventy-five cents.", null, 0),
            ("exercise.cashier_npc.purchase_total.1", "exercise", null, "purchase_total", 1),
            ("exercise.cashier_npc.purchase_total.2", "exercise", null, "purchase_total", 2),
            ("market.cashier.line.2", "line", "We have reusable bags near the register, or would you prefer paper bags instead?", null, 0),
            ("exercise.cashier_npc.bag_choice.1", "exercise", null, "bag_choice", 1),
            ("market.cashier.line.3", "line", "What payment method are you using today, and would you also like a printed receipt?", null, 0),
            ("exercise.cashier_npc.payment_and_receipt.1", "exercise", null, "payment_and_receipt", 1),
            ("market.cashier.finished", "action", null, null, 0),
            ("market.exit", "action", null, null, 0),
            ("exercise.cashier_npc.checkout_vocabulary.1", "exercise", null, "checkout_vocabulary", 1),
            ("market.review", "action", null, null, 0),
        },
    };

    private static readonly Dictionary<string, (string Id, string Tipo, string Texto, string Ponto, int Ordem)[]> PerfisHome = new()
    {
        ["A1"] = new (string, string, string, string, int)[]
        {
            ("home.segment.father_npc.1", "action", null, null, 0),
            ("home.segment.brother_npc.1", "action", null, null, 0),
            ("home.segment.mother_npc.1", "action", null, null, 0),
            ("home.line.mother_npc.0", "line", "Hey. How are you?", null, 0),
            ("exercise.mother_npc.greeting.1", "exercise", null, "greeting", 1),
            ("home.event.exercicio_encerrado.mother_npc.greeting.1", "action", null, null, 0),
            ("home.line.mother_npc.1", "line", "How was your day?", null, 0),
            ("exercise.mother_npc.day_conversation.2", "exercise", null, "day_conversation", 2),
            ("home.event.exercicio_encerrado.mother_npc.day_conversation.2", "action", null, null, 0),
            ("home.line.mother_npc.2", "line", "Look! We have a new bathroom.", null, 0),
            ("home.explore.banheiro", "action", null, null, 0),
            ("home.line.mother_npc.3", "line", "How is your work?", null, 0),
            ("exercise.mother_npc.work_conversation.4", "exercise", null, "work_conversation", 4),
            ("home.event.exercicio_encerrado.mother_npc.work_conversation.4", "action", null, null, 0),
            ("home.segment.brother_npc.2", "action", null, null, 0),
            ("exercise.brother_npc.school_and_dog.5", "exercise", null, "school_and_dog", 5),
            ("home.line.brother_npc.1", "line", "I usually do my homework and then play with the dog.", null, 0),
            ("home.line.brother_npc.2", "line", "He likes playing with his ball.", null, 0),
            ("exercise.brother_npc.school_and_dog.7", "exercise", null, "school_and_dog", 7),
            ("home.event.conversa_encerrada.brother_npc", "action", null, null, 0),
            ("home.segment.mother_npc.2", "action", null, null, 0),
            ("home.line.mother_npc.4", "line", "Dinner is ready!", null, 0),
            ("home.dinner.table", "action", null, null, 0),
            ("home.dinner.fade", "action", null, null, 0),
            ("home.segment.father_npc.2", "action", null, null, 0),
            ("home.line.father_npc.1", "line", "It was nice to see you.", null, 0),
            ("home.segment.mother_npc.3", "action", null, null, 0),
            ("exercise.mother_npc.farewell.8", "exercise", null, "farewell", 8),
            ("home.dialogue.finished", "action", null, null, 0),
            ("home.exit", "action", null, null, 0),
            ("exercise.mother_npc.farewell.9", "exercise", null, "farewell", 9),
            ("home.review", "action", null, null, 0),
        },
        ["A1-A2"] = new (string, string, string, string, int)[]
        {
            ("home.segment.father_npc.1", "action", null, null, 0),
            ("home.segment.brother_npc.1", "action", null, null, 0),
            ("home.segment.mother_npc.1", "action", null, null, 0),
            ("home.line.mother_npc.0", "line", "Hi! It's so nice to have you home. How are you doing?", null, 0),
            ("exercise.mother_npc.greeting.1", "exercise", null, "greeting", 1),
            ("home.event.exercicio_encerrado.mother_npc.greeting.1", "action", null, null, 0),
            ("home.line.mother_npc.1", "line", "How was your day? Did anything interesting happen?", null, 0),
            ("exercise.mother_npc.day_conversation.2", "exercise", null, "day_conversation", 2),
            ("home.event.exercicio_encerrado.mother_npc.day_conversation.2", "action", null, null, 0),
            ("home.line.mother_npc.2", "line", "Look! We have made some changes to the bathroom. What do you think?", null, 0),
            ("home.explore.banheiro", "action", null, null, 0),
            ("exercise.mother_npc.work_conversation.5", "exercise", null, "work_conversation", 5),
            ("home.line.mother_npc.3", "line", "I've had a busy day at work, but everything is going well.", null, 0),
            ("home.event.marco_fluxo.mae_fala_3", "action", null, null, 0),
            ("home.segment.father_npc.2", "action", null, null, 0),
            ("exercise.father_npc.work_conversation.7", "exercise", null, "work_conversation", 7),
            ("home.line.father_npc.1", "line", "I've been busy at work, but things are going well.", null, 0),
            ("home.event.marco_fluxo.pai_fala_1", "action", null, null, 0),
            ("home.segment.brother_npc.2", "action", null, null, 0),
            ("exercise.brother_npc.school_and_dog.9", "exercise", null, "school_and_dog", 9),
            ("home.line.brother_npc.1", "line", "School has been going well. I usually do my homework before playing with the dog.", null, 0),
            ("exercise.brother_npc.school_and_dog.10", "exercise", null, "school_and_dog", 10),
            ("home.line.brother_npc.2", "line", "He loves playing with his ball in the backyard. We played together yesterday!", null, 0),
            ("exercise.brother_npc.school_and_dog.11", "exercise", null, "school_and_dog", 11),
            ("home.event.conversa_encerrada.brother_npc", "action", null, null, 0),
            ("home.segment.mother_npc.2", "action", null, null, 0),
            ("home.line.mother_npc.4", "line", "Dinner is ready! Come and join us at the table.", null, 0),
            ("home.dinner.table", "action", null, null, 0),
            ("home.dinner.fade", "action", null, null, 0),
            ("home.segment.father_npc.3", "action", null, null, 0),
            ("home.line.father_npc.2", "line", "Are you staying with us tonight?", null, 0),
            ("exercise.father_npc.farewell.12", "exercise", null, "farewell", 12),
            ("home.segment.mother_npc.3", "action", null, null, 0),
            ("home.dialogue.finished", "action", null, null, 0),
            ("home.exit", "action", null, null, 0),
            ("exercise.mother_npc.farewell.13", "exercise", null, "farewell", 13),
            ("home.review", "action", null, null, 0),
        },
        ["A2"] = new (string, string, string, string, int)[]
        {
            ("home.segment.brother_npc.1", "action", null, null, 0),
            ("home.segment.mother_npc.1", "action", null, null, 0),
            ("home.line.mother_npc.0", "line", "Hi! It's so good to see you. How have you been?", null, 0),
            ("exercise.mother_npc.greeting.1", "exercise", null, "greeting", 1),
            ("home.event.exercicio_encerrado.mother_npc.greeting.1", "action", null, null, 0),
            ("home.line.mother_npc.1", "line", "I’m great, thanks. How was your day?", null, 0),
            ("exercise.mother_npc.day_conversation.2", "exercise", null, "day_conversation", 2),
            ("home.event.exercicio_encerrado.mother_npc.day_conversation.2", "action", null, null, 0),
            ("home.line.mother_npc.2", "line", "We changed the room while you were away. Do you like it?", null, 0),
            ("home.explore.quarto", "action", null, null, 0),
            ("home.segment.father_npc.1", "action", null, null, 0),
            ("exercise.father_npc.work_conversation.5", "exercise", null, "work_conversation", 5),
            ("home.event.marco_fluxo.pai_fala_0", "action", null, null, 0),
            ("home.segment.brother_npc.2", "action", null, null, 0),
            ("exercise.brother_npc.school_and_dog.6", "exercise", null, "school_and_dog", 6),
            ("home.line.brother_npc.1", "line", "I like school, but I prefer spending time playing with the dog.", null, 0),
            ("exercise.brother_npc.school_and_dog.7", "exercise", null, "school_and_dog", 7),
            ("home.line.brother_npc.2", "line", "He really likes his ball. Yesterday we played in the backyard for an hour.", null, 0),
            ("home.event.marco_fluxo.irmao_fala_2", "action", null, null, 0),
            ("exercise.brother_npc.pets.8", "exercise", null, "pets", 8),
            ("home.event.exercicio_encerrado.brother_npc.pets.8", "action", null, null, 0),
            ("home.segment.mother_npc.2", "action", null, null, 0),
            ("home.line.mother_npc.3", "line", "Dinner is ready. Come to the table, please.", null, 0),
            ("home.dinner.table", "action", null, null, 0),
            ("home.dinner.fade", "action", null, null, 0),
            ("home.segment.father_npc.2", "action", null, null, 0),
            ("home.line.father_npc.1", "line", "It was great to see you. Come back soon!", null, 0),
            ("home.segment.mother_npc.3", "action", null, null, 0),
            ("exercise.mother_npc.farewell.9", "exercise", null, "farewell", 9),
            ("home.dialogue.finished", "action", null, null, 0),
            ("home.exit", "action", null, null, 0),
            ("exercise.mother_npc.farewell.10", "exercise", null, "farewell", 10),
            ("home.review", "action", null, null, 0),
        },
        ["A2-B1"] = new (string, string, string, string, int)[]
        {
            ("home.segment.brother_npc.1", "action", null, null, 0),
            ("home.segment.father_npc.1", "action", null, null, 0),
            ("home.line.father_npc.0", "line", "It's been a while! How have things been going for you?", null, 0),
            ("home.segment.mother_npc.1", "action", null, null, 0),
            ("exercise.mother_npc.routine.3", "exercise", null, "routine", 3),
            ("home.event.exercicio_encerrado.mother_npc.routine.3", "action", null, null, 0),
            ("home.segment.father_npc.2", "action", null, null, 0),
            ("exercise.father_npc.greeting.2", "exercise", null, "greeting", 2),
            ("home.event.exercicio_encerrado.father_npc.greeting.2", "action", null, null, 0),
            ("home.segment.mother_npc.2", "action", null, null, 0),
            ("home.line.mother_npc.1", "line", "We decided to renovate the bathroom while you were away. What do you think of the changes?", null, 0),
            ("home.explore.banheiro", "action", null, null, 0),
            ("exercise.mother_npc.home_changes.5", "exercise", null, "home_changes", 5),
            ("home.event.exercicio_encerrado.mother_npc.home_changes.5", "action", null, null, 0),
            ("home.segment.father_npc.3", "action", null, null, 0),
            ("exercise.father_npc.work_conversation.6", "exercise", null, "work_conversation", 6),
            ("home.line.father_npc.1", "line", "Work has been quite busy lately. I'm currently involved in a new project, and it's been an interesting experience.", null, 0),
            ("home.event.marco_fluxo.pai_fala_1", "action", null, null, 0),
            ("home.segment.mother_npc.3", "action", null, null, 0),
            ("exercise.mother_npc.work_conversation.7", "exercise", null, "work_conversation", 7),
            ("home.event.exercicio_encerrado.mother_npc.work_conversation.7", "action", null, null, 0),
            ("home.line.mother_npc.2", "line", "Work has been quite demanding recently, but I'm enjoying the new responsibilities.", null, 0),
            ("home.segment.brother_npc.2", "action", null, null, 0),
            ("exercise.brother_npc.school_and_dog.8", "exercise", null, "school_and_dog", 8),
            ("home.line.brother_npc.1", "line", "School has been pretty interesting. I've been trying to keep up with my homework, but I still make time to play with the dog.", null, 0),
            ("exercise.brother_npc.school_and_dog.9", "exercise", null, "school_and_dog", 9),
            ("home.line.brother_npc.2", "line", "He has been enjoying our games in the backyard. He especially loves playing fetch with his ball.", null, 0),
            ("exercise.brother_npc.pets.10", "exercise", null, "pets", 10),
            ("home.event.exercicio_encerrado.brother_npc.pets.10", "action", null, null, 0),
            ("exercise.brother_npc.pets.11", "exercise", null, "pets", 11),
            ("home.event.conversa_encerrada.brother_npc", "action", null, null, 0),
            ("home.segment.mother_npc.4", "action", null, null, 0),
            ("home.line.mother_npc.3", "line", "Dinner is ready, everyone. I hope you're hungry!", null, 0),
            ("home.dinner.table", "action", null, null, 0),
            ("home.dinner.fade", "action", null, null, 0),
            ("home.segment.father_npc.4", "action", null, null, 0),
            ("home.line.father_npc.2", "line", "Are you planning to stay overnight, or will you be heading back home later?", null, 0),
            ("home.segment.mother_npc.5", "action", null, null, 0),
            ("home.line.mother_npc.4", "line", "It was really nice having you home. I hope you can visit us again soon!", null, 0),
            ("home.dialogue.finished", "action", null, null, 0),
            ("home.exit", "action", null, null, 0),
            ("exercise.mother_npc.farewell.13", "exercise", null, "farewell", 13),
            ("home.review", "action", null, null, 0),
        },
        ["B1"] = new (string, string, string, string, int)[]
        {
            ("home.segment.brother_npc.1", "action", null, null, 0),
            ("home.segment.mother_npc.1", "action", null, null, 0),
            ("home.segment.father_npc.1", "action", null, null, 0),
            ("home.line.father_npc.0", "line", "So, how have things been going lately?", null, 0),
            ("exercise.father_npc.greeting.1", "exercise", null, "greeting", 1),
            ("home.event.exercicio_encerrado.father_npc.greeting.1", "action", null, null, 0),
            ("exercise.father_npc.routine.2", "exercise", null, "routine", 2),
            ("home.line.father_npc.1", "line", "Work has been going well. I've been busy with a new project, but I enjoy it.", null, 0),
            ("home.event.marco_fluxo.pai_fala_1", "action", null, null, 0),
            ("home.segment.mother_npc.2", "action", null, null, 0),
            ("home.line.mother_npc.1", "line", "We made a few changes to the kitchen while you were away. What do you think?", null, 0),
            ("home.explore.cozinha", "action", null, null, 0),
            ("exercise.mother_npc.work_conversation.4", "exercise", null, "work_conversation", 4),
            ("home.event.exercicio_encerrado.mother_npc.work_conversation.4", "action", null, null, 0),
            ("home.line.mother_npc.2", "line", "It's been good. My team is working on an interesting project, so the days go by quickly.", null, 0),
            ("home.segment.brother_npc.2", "action", null, null, 0),
            ("exercise.brother_npc.school_and_dog.5", "exercise", null, "school_and_dog", 5),
            ("home.line.brother_npc.1", "line", "I like school, but honestly I'd rather spend time with the dog after classes.", null, 0),
            ("exercise.brother_npc.school_and_dog.6", "exercise", null, "school_and_dog", 6),
            ("home.line.brother_npc.2", "line", "He loves playing fetch with his ball and running around in the backyard.", null, 0),
            ("home.event.marco_fluxo.irmao_fala_2", "action", null, null, 0),
            ("exercise.brother_npc.pets.7", "exercise", null, "pets", 7),
            ("home.event.exercicio_encerrado.brother_npc.pets.7", "action", null, null, 0),
            ("home.segment.mother_npc.3", "action", null, null, 0),
            ("home.line.mother_npc.3", "line", "Dinner is ready, everyone. Come to the table, please!", null, 0),
            ("home.dinner.table", "action", null, null, 0),
            ("home.dinner.fade", "action", null, null, 0),
            ("home.segment.father_npc.2", "action", null, null, 0),
            ("home.line.father_npc.2", "line", "Are you staying for the night?", null, 0),
            ("exercise.father_npc.dinner_plans.8", "exercise", null, "dinner_plans", 8),
            ("home.event.exercicio_encerrado.father_npc.dinner_plans.8", "action", null, null, 0),
            ("home.segment.mother_npc.4", "action", null, null, 0),
            ("home.line.mother_npc.4", "line", "It was really nice having you here.", null, 0),
            ("exercise.mother_npc.farewell.9", "exercise", null, "farewell", 9),
            ("home.event.exercicio_encerrado.mother_npc.farewell.9", "action", null, null, 0),
            ("home.association.ready", "action", null, null, 0),
            ("exercise.mother_npc.farewell.10", "exercise", null, "farewell", 10),
            ("home.review", "action", null, null, 0),
        },
    };

    private const string AssociacaoAirport = "exercise.checkin_npc.checkin_vocabulary.1";
    private static readonly Dictionary<string, (string Id, string Tipo, string Texto, string Ponto, int Ordem)[]> PerfisAirport =
        new(StringComparer.Ordinal)
        {
            ["A1"] = new (string, string, string, string, int)[]
            {
                ("airport.info.start", "action", null, null, 0),
                ("exercise.airport_info_npc.checkin_location.1", "exercise", null, "checkin_location", 1),
                ("airport.info.line.A1.1", "line", "Go up the stairs. Then go straight ahead.", null, 0),
                ("airport.info.finished", "action", null, null, 0),
                ("airport.checkin.start", "action", null, null, 0),
                ("airport.checkin.line.A1.1", "line", "Can I see your passport, please?", null, 0),
                ("airport.checkin.line.A1.2", "line", "Here is your boarding pass. Your gate is twelve.", null, 0),
                ("exercise.checkin_npc.gate_number.1", "exercise", null, "gate_number", 1),
                ("exercise.checkin_npc.checkin_vocabulary.1", "exercise", null, "checkin_vocabulary", 1),
                ("airport.checkin.finished", "action", null, null, 0),
                ("airport.card.available", "action", null, null, 0),
                ("airport.gate.wait", "action", null, null, 0),
                ("airport.review", "action", null, null, 0),
            },
            ["A1-A2"] = new (string, string, string, string, int)[]
            {
                ("airport.info.start", "action", null, null, 0),
                ("exercise.airport_info_npc.checkin_location.1", "exercise", null, "checkin_location", 1),
                ("airport.info.line.A1-A2.1", "line", "The check-in desks are on the second floor.", null, 0),
                ("exercise.airport_info_npc.checkin_directions.1", "exercise", null, "checkin_directions", 1),
                ("airport.info.line.A1-A2.2", "line", "Take the escalator upstairs and walk straight ahead. You will find the desks on your left.", null, 0),
                ("airport.info.finished", "action", null, null, 0),
                ("airport.checkin.start", "action", null, null, 0),
                ("airport.checkin.line.A1-A2.1", "line", "May I see your passport and booking confirmation, please?", null, 0),
                ("airport.event.documentos_solicitados", "action", null, null, 0),
                ("exercise.checkin_npc.travel_documents.1", "exercise", null, "travel_documents", 1),
                ("airport.exercise.travel_documents.1.event", "action", null, null, 0),
                ("airport.checkin.line.A1-A2.2", "line", "Here is your boarding pass. Your gate is eighteen, and boarding starts at 2:30 p.m.", null, 0),
                ("exercise.checkin_npc.gate_number.1", "exercise", null, "gate_number", 1),
                ("exercise.checkin_npc.checkin_vocabulary.1", "exercise", null, "checkin_vocabulary", 1),
                ("airport.gate.prepare", "action", null, null, 0),
                ("airport.checkin.finished", "action", null, null, 0),
                ("airport.card.available", "action", null, null, 0),
                ("airport.gate.wait", "action", null, null, 0),
                ("airport.review", "action", null, null, 0),
            },
            ["A2"] = new (string, string, string, string, int)[]
            {
                ("airport.info.start", "action", null, null, 0),
                ("exercise.airport_info_npc.checkin_location.1", "exercise", null, "checkin_location", 1),
                ("airport.info.line.A2.1", "line", "Check-in for your airline is on the second floor.", null, 0),
                ("exercise.airport_info_npc.checkin_directions.1", "exercise", null, "checkin_directions", 1),
                ("exercise.airport_info_npc.walking_time.1", "exercise", null, "walking_time", 1),
                ("airport.info.line.A2.2", "line", "Take the escalator up, then walk straight. You will see the check-in desks on your left.", null, 0),
                ("airport.info.line.A2.3", "line", "It takes about five minutes. Have a nice trip!", null, 0),
                ("airport.info.finished", "action", null, null, 0),
                ("airport.checkin.start", "action", null, null, 0),
                ("exercise.checkin_npc.destination.1", "exercise", null, "destination", 1),
                ("airport.exercise.destination.1.event", "action", null, null, 0),
                ("airport.checkin.line.A2.1", "line", "May I see your passport and booking confirmation, please?", null, 0),
                ("exercise.checkin_npc.travel_documents.1", "exercise", null, "travel_documents", 1),
                ("airport.exercise.travel_documents.1.event", "action", null, null, 0),
                ("airport.checkin.line.A2.2", "line", "Do you have any bags to check in?", null, 0),
                ("exercise.checkin_npc.checked_baggage.1", "exercise", null, "checked_baggage", 1),
                ("airport.exercise.checked_baggage.1.event", "action", null, null, 0),
                ("airport.checkin.line.A2.3", "line", "Your gate is eighteen, and boarding starts at 2:30 p.m. Have a nice flight!", null, 0),
                ("exercise.checkin_npc.boarding_time.1", "exercise", null, "boarding_time", 1),
                ("airport.exercise.boarding_time.1.event", "action", null, null, 0),
                ("exercise.checkin_npc.gate_number.1", "exercise", null, "gate_number", 1),
                ("airport.event.portao_liberado", "action", null, null, 0),
                ("airport.gate.prepare", "action", null, null, 0),
                ("exercise.checkin_npc.checkin_vocabulary.1", "exercise", null, "checkin_vocabulary", 1),
                ("airport.checkin.finished", "action", null, null, 0),
                ("airport.gate.wait", "action", null, null, 0),
                ("airport.review", "action", null, null, 0),
            },
            ["A2-B1"] = new (string, string, string, string, int)[]
            {
                ("airport.info.start", "action", null, null, 0),
                ("exercise.airport_info_npc.checkin_location.1", "exercise", null, "checkin_location", 1),
                ("airport.exercise.checkin_location.1.event", "action", null, null, 0),
                ("airport.info.line.A2-B1.1", "line", "Your airline's check-in desks are located on the second floor.", null, 0),
                ("exercise.airport_info_npc.checkin_directions.1", "exercise", null, "checkin_directions", 1),
                ("airport.exercise.checkin_directions.1.event", "action", null, null, 0),
                ("airport.info.line.A2-B1.2", "line", "Take the escalator behind me, turn right at the top, and walk past the cafés. The desks will be on your left.", null, 0),
                ("exercise.airport_info_npc.walking_time.1", "exercise", null, "walking_time", 1),
                ("airport.exercise.walking_time.1.event", "action", null, null, 0),
                ("airport.info.line.A2-B1.3", "line", "It should take around five minutes. I recommend heading there now, as the queues can get quite long.", null, 0),
                ("airport.info.finished", "action", null, null, 0),
                ("airport.checkin.start", "action", null, null, 0),
                ("exercise.checkin_npc.destination.1", "exercise", null, "destination", 1),
                ("airport.exercise.destination.1.event", "action", null, null, 0),
                ("airport.checkin.line.A2-B1.1", "line", "Could I see your passport and booking confirmation, please?", null, 0),
                ("exercise.checkin_npc.travel_documents.1", "exercise", null, "travel_documents", 1),
                ("airport.exercise.travel_documents.1.event", "action", null, null, 0),
                ("airport.checkin.line.A2-B1.2", "line", "Are you checking any bags today? Your checked luggage will be transferred automatically to your connecting flight.", null, 0),
                ("exercise.checkin_npc.baggage_transfer.1", "exercise", null, "baggage_transfer", 1),
                ("airport.exercise.baggage_transfer.1.event", "action", null, null, 0),
                ("airport.checkin.line.A2-B1.3", "line", "Your next flight leaves from gate 24. Boarding starts at 2:30 p.m. Please check the departure screens for any updates.", null, 0),
                ("exercise.checkin_npc.checkin_vocabulary.1", "exercise", null, "checkin_vocabulary", 1),
                ("airport.checkin.finished", "action", null, null, 0),
                ("airport.card.available", "action", null, null, 0),
                ("airport.gate.wait", "action", null, null, 0),
                ("airport.review", "action", null, null, 0),
            },
            ["B1"] = new (string, string, string, string, int)[]
            {
                ("airport.info.start", "action", null, null, 0),
                ("exercise.airport_info_npc.checkin_location.1", "exercise", null, "checkin_location", 1),
                ("airport.exercise.checkin_location.1.event", "action", null, null, 0),
                ("airport.info.line.B1.1", "line", "Sure. The check-in desks for your airline are on the second floor.", null, 0),
                ("exercise.airport_info_npc.checkin_directions.1", "exercise", null, "checkin_directions", 1),
                ("airport.info.line.B1.2", "line", "Take the escalator behind me, and when you get to the top, turn right. Walk past the cafés and you'll see the desks on your left, just before security.", null, 0),
                ("exercise.airport_info_npc.walking_time.1", "exercise", null, "walking_time", 1),
                ("airport.info.line.B1.3", "line", "It should take you about five minutes, but I'd go now because the lines get long in the morning.", null, 0),
                ("exercise.airport_info_npc.further_assistance.1", "exercise", null, "further_assistance", 1),
                ("airport.info.line.B1.4", "line", "If you need anything else, you can find me here or at any information desk. Have a good flight!", null, 0),
                ("airport.info.finished", "action", null, null, 0),
                ("airport.checkin.start", "action", null, null, 0),
                ("exercise.checkin_npc.destination.1", "exercise", null, "destination", 1),
                ("airport.exercise.destination.1.event", "action", null, null, 0),
                ("airport.checkin.line.B1.1", "line", "Could I see your passport and booking confirmation, please?", null, 0),
                ("exercise.checkin_npc.travel_documents.1", "exercise", null, "travel_documents", 1),
                ("airport.exercise.travel_documents.1.event", "action", null, null, 0),
                ("airport.checkin.line.B1.2", "line", "Are you checking any bags today?", null, 0),
                ("airport.checkin.line.B1.3", "line", "You have a connecting flight, so your checked bag will be transferred automatically. Your second flight leaves from gate 24.", null, 0),
                ("exercise.checkin_npc.baggage_transfer.1", "exercise", null, "baggage_transfer", 1),
                ("airport.exercise.baggage_transfer.1.event", "action", null, null, 0),
                ("airport.checkin.line.B1.4", "line", "Please check the departure screens in case the gate changes. Boarding usually starts 40 minutes before departure.", null, 0),
                ("airport.event.portao_liberado", "action", null, null, 0),
                ("airport.gate.prepare", "action", null, null, 0),
                ("exercise.checkin_npc.checkin_vocabulary.1", "exercise", null, "checkin_vocabulary", 1),
                ("airport.checkin.finished", "action", null, null, 0),
                ("airport.gate.wait", "action", null, null, 0),
                ("airport.review", "action", null, null, 0),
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
        bool airport = Inteiro(manifesto?["scenario_id"], 2);
        bool home = Inteiro(manifesto?["scenario_id"], 5);
        bool market = Inteiro(manifesto?["scenario_id"], 1);
        bool restaurant = Inteiro(manifesto?["scenario_id"], 7);
        int cenario = restaurant ? 7 : market ? 1 : home ? 5 : airport ? 2 : college ? 8 : loja ? 3 : hotel ? 4 : 6;
        string nivel = Texto(manifesto?["level"]);
        bool visitorA1 = cenario == 6 && nivel == "A1";
        var perfil = restaurant ? PerfisRestaurant.GetValueOrDefault(nivel) : market ? PerfisMarket.GetValueOrDefault(nivel) : home ? PerfisHome.GetValueOrDefault(nivel) : airport ? PerfisAirport.GetValueOrDefault(nivel) : college ? PerfisCollege.GetValueOrDefault(nivel) : loja ? PerfisLoja.GetValueOrDefault(nivel) : hotel ? PerfisHotel.GetValueOrDefault(nivel) : visitorA1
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
        var missoesEsperadas = (restaurant ? MissoesRestaurant.Criar(nivel) : market ? MissoesLocaisMarketAirport.Criar("Market", nivel) : home ? MissoesHome.Criar(nivel) : airport ? MissoesLocaisMarketAirport.Criar("Airport", nivel) : college ? MissoesCollege.Criar(nivel) : loja ? MissoesClothingStore.Criar(nivel) : hotel ? MissoesHotel.Criar(nivel) : MissoesVisitorCenter.Criar(nivel))?.Definicoes;
        if (!visitorA1)
        {
            var definicoes = new CatalogoMissoes(manifesto["missions"].ToObject<List<CatalogoMissoes.Definicao>>(),
                nivel, CheckpointJogo.NomeCenario(cenario)).Definicoes;
            if (!definicoes.Select(IdentidadeMissao).SequenceEqual(missoesEsperadas.Select(IdentidadeMissao)))
                throw new InvalidDataException("As regras da miss?o divergem do perfil do n?vel.");
        }
        int fimAtendimento = Array.FindIndex(perfil, p => p.Id == (airport ? AssociacaoAirport : college ? AssociacaoCollege : loja ? AssociacaoLoja : hotel ? EncerrarHotel : EncerrarAtendimento));
        if (restaurant)
            fimAtendimento = perfil.Length - 2;
        if (market)
            fimAtendimento = Array.FindIndex(perfil, p => p.Id == "market.cashier.finished");
        if (home)
            fimAtendimento = Array.FindIndex(perfil, p => p.Id == (nivel == "B1" ? "home.association.ready" : "home.dialogue.finished"));
        if (hotel)
            fimAtendimento = Math.Min(fimAtendimento, Array.FindIndex(perfil, p => p.Id == AssociacaoHotel));
        string ator = restaurant ? MissoesRestaurant.Garcom : market ? "bakery_npc" : airport ? "airport_info_npc" : college ? MissoesCollege.Recepcao : loja ? MissoesClothingStore.NpcKey : hotel ? MissoesHotel.Recepcao : NpcVisitor;
        string associacao = restaurant ? "exercise.restaurant_waiter_npc.restaurant_vocabulary.1" : market ? "exercise.cashier_npc.checkout_vocabulary.1" : home ? perfil[^2].Id : airport ? AssociacaoAirport : college ? AssociacaoCollege : loja ? AssociacaoLoja : hotel ? AssociacaoHotel : AssociacaoChegada;
        int protecao = 0;
        foreach (var passo in passos)
        {
            if (passo is not JObject etapa)
                throw new InvalidDataException("Etapa invalida.");

            string id = Texto(etapa["step_id"]);
            string tipo = Texto(etapa["kind"]);
            if (restaurant)
                ator = id switch
                {
                    "restaurant.customer.start" => MissoesRestaurant.Cliente,
                    "restaurant.table.return" => MissoesRestaurant.Garcom,
                    _ => ator
                };
            if (market)
                ator = id switch
                {
                    "market.bakery.start" => "bakery_npc",
                    "market.shelf.start" => "shelf_npc",
                    "market.cashier.start" => "cashier_npc",
                    _ => ator
                };
            if (home && id.StartsWith("home.segment.", StringComparison.Ordinal) && protegidas.ContainsKey(id))
                ator = id.Split('.')[2];
            if (airport && id == "airport.checkin.start") ator = "checkin_npc";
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
            else if (protecao > fimAtendimento || tipo is not ("line" or "exercise") || (home && protecao == 0)
                     || (restaurant && (protecao == 0 || perfil[protecao - 1].Id is
                         "restaurant.table.stand" or "restaurant.customer.finished"))
                     || (market && (protecao == 0 || perfil[protecao - 1].Id is
                         "market.shop" or "market.bakery.finished" or "market.shelf.finished"))
                     || (airport && (protecao == 0 || perfil[protecao - 1].Id == "airport.info.finished"))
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
        string pontoFinal = cenario == 7 ? "restaurant_vocabulary" : cenario == 1 ? "checkout_vocabulary" : cenario == 5 ? "farewell" : cenario == 2 ? "checkin_vocabulary" : cenario == 8 ? "enrollment_vocabulary" : cenario == 3 ? "clothing_vocabulary" : cenario == 4 ? RecepcionistHotelNPC.VocabularioHotel : "arrival_vocabulary";
        string tipo = Texto((dados["tipo"] as JObject)?["nome"]);
        if ((dados.ContainsKey("id") && !Positivo(dados["id"])) || !Positivo(dados["ordem"]) || !Chave.IsMatch(ponto)
            || !Inteiro(dados["id_cenario"], cenario) || Texto(dados["nivel"]) != nivel
            || string.IsNullOrWhiteSpace(Texto(dados["enunciado"])) || !TiposExercicio.Contains(tipo)
            || (associacaoFinal ? ponto != pontoFinal || (cenario != 5 && !Inteiro(dados["ordem"], 1)) || tipo != "Association"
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
            var modo = ModoJogoManager.Instance;
            if (modo != null && modo.DiagnosticoUiRV)
                UnityEngine.Debug.Log($"[RV/Roteiro] etapa={etapa.Id} tipo={etapa.Tipo} origem={(cursor == null ? "inicio" : "retomada")}");

            switch (etapa.Tipo)
            {
                case "line":
                    await falar(etapa.Id, etapa.Texto);
                    break;
                case "exercise":
                    var item = ObterExercicio(etapa.Id);
                    if (CheckpointDinamicoEditor.Ativo is { } checkpoint)
                        await checkpoint.AguardarRenovacaoDoAtendimento(cancelamento);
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

// Unicode 14.0 default case folding, shared with Python 3.11 str.casefold().
internal static class ComparacaoRespostaDinamica
{
    private const string Tabela =
        "41=61;42=62;43=63;44=64;45=65;46=66;47=67;48=68;49=69;4A=6A;4B=6B;4C=6C;4D=6D;4E=6E;4F=6F;50=70;51=71;52=72;53=73;54=74;55=75;56=76;57=77;58=78;59=79;5A=7A;B5=3BC;C0=E0;C1=E1;C2=E2;C3=E3;C4=E4;C5=E5;C6=E6;C7=E7;C8=E8;" +
        "C9=E9;CA=EA;CB=EB;CC=EC;CD=ED;CE=EE;CF=EF;D0=F0;D1=F1;D2=F2;D3=F3;D4=F4;D5=F5;D6=F6;D8=F8;D9=F9;DA=FA;DB=FB;DC=FC;DD=FD;DE=FE;DF=73,73;100=101;102=103;104=105;106=107;108=109;10A=10B;10C=10D;10E=10F;110=111;112=113;114=115;116=117;118=119;11A=11B;" +
        "11C=11D;11E=11F;120=121;122=123;124=125;126=127;128=129;12A=12B;12C=12D;12E=12F;130=69,307;132=133;134=135;136=137;139=13A;13B=13C;13D=13E;13F=140;141=142;143=144;145=146;147=148;149=2BC,6E;14A=14B;14C=14D;14E=14F;150=151;152=153;154=155;156=157;158=159;15A=15B;15C=15D;15E=15F;160=161;162=163;" +
        "164=165;166=167;168=169;16A=16B;16C=16D;16E=16F;170=171;172=173;174=175;176=177;178=FF;179=17A;17B=17C;17D=17E;17F=73;181=253;182=183;184=185;186=254;187=188;189=256;18A=257;18B=18C;18E=1DD;18F=259;190=25B;191=192;193=260;194=263;196=269;197=268;198=199;19C=26F;19D=272;19F=275;1A0=1A1;" +
        "1A2=1A3;1A4=1A5;1A6=280;1A7=1A8;1A9=283;1AC=1AD;1AE=288;1AF=1B0;1B1=28A;1B2=28B;1B3=1B4;1B5=1B6;1B7=292;1B8=1B9;1BC=1BD;1C4=1C6;1C5=1C6;1C7=1C9;1C8=1C9;1CA=1CC;1CB=1CC;1CD=1CE;1CF=1D0;1D1=1D2;1D3=1D4;1D5=1D6;1D7=1D8;1D9=1DA;1DB=1DC;1DE=1DF;1E0=1E1;1E2=1E3;1E4=1E5;1E6=1E7;1E8=1E9;1EA=1EB;" +
        "1EC=1ED;1EE=1EF;1F0=6A,30C;1F1=1F3;1F2=1F3;1F4=1F5;1F6=195;1F7=1BF;1F8=1F9;1FA=1FB;1FC=1FD;1FE=1FF;200=201;202=203;204=205;206=207;208=209;20A=20B;20C=20D;20E=20F;210=211;212=213;214=215;216=217;218=219;21A=21B;21C=21D;21E=21F;220=19E;222=223;224=225;226=227;228=229;22A=22B;22C=22D;22E=22F;" +
        "230=231;232=233;23A=2C65;23B=23C;23D=19A;23E=2C66;241=242;243=180;244=289;245=28C;246=247;248=249;24A=24B;24C=24D;24E=24F;345=3B9;370=371;372=373;376=377;37F=3F3;386=3AC;388=3AD;389=3AE;38A=3AF;38C=3CC;38E=3CD;38F=3CE;390=3B9,308,301;391=3B1;392=3B2;393=3B3;394=3B4;395=3B5;396=3B6;397=3B7;398=3B8;" +
        "399=3B9;39A=3BA;39B=3BB;39C=3BC;39D=3BD;39E=3BE;39F=3BF;3A0=3C0;3A1=3C1;3A3=3C3;3A4=3C4;3A5=3C5;3A6=3C6;3A7=3C7;3A8=3C8;3A9=3C9;3AA=3CA;3AB=3CB;3B0=3C5,308,301;3C2=3C3;3CF=3D7;3D0=3B2;3D1=3B8;3D5=3C6;3D6=3C0;3D8=3D9;3DA=3DB;3DC=3DD;3DE=3DF;3E0=3E1;3E2=3E3;3E4=3E5;3E6=3E7;3E8=3E9;3EA=3EB;3EC=3ED;" +
        "3EE=3EF;3F0=3BA;3F1=3C1;3F4=3B8;3F5=3B5;3F7=3F8;3F9=3F2;3FA=3FB;3FD=37B;3FE=37C;3FF=37D;400=450;401=451;402=452;403=453;404=454;405=455;406=456;407=457;408=458;409=459;40A=45A;40B=45B;40C=45C;40D=45D;40E=45E;40F=45F;410=430;411=431;412=432;413=433;414=434;415=435;416=436;417=437;418=438;" +
        "419=439;41A=43A;41B=43B;41C=43C;41D=43D;41E=43E;41F=43F;420=440;421=441;422=442;423=443;424=444;425=445;426=446;427=447;428=448;429=449;42A=44A;42B=44B;42C=44C;42D=44D;42E=44E;42F=44F;460=461;462=463;464=465;466=467;468=469;46A=46B;46C=46D;46E=46F;470=471;472=473;474=475;476=477;478=479;" +
        "47A=47B;47C=47D;47E=47F;480=481;48A=48B;48C=48D;48E=48F;490=491;492=493;494=495;496=497;498=499;49A=49B;49C=49D;49E=49F;4A0=4A1;4A2=4A3;4A4=4A5;4A6=4A7;4A8=4A9;4AA=4AB;4AC=4AD;4AE=4AF;4B0=4B1;4B2=4B3;4B4=4B5;4B6=4B7;4B8=4B9;4BA=4BB;4BC=4BD;4BE=4BF;4C0=4CF;4C1=4C2;4C3=4C4;4C5=4C6;4C7=4C8;" +
        "4C9=4CA;4CB=4CC;4CD=4CE;4D0=4D1;4D2=4D3;4D4=4D5;4D6=4D7;4D8=4D9;4DA=4DB;4DC=4DD;4DE=4DF;4E0=4E1;4E2=4E3;4E4=4E5;4E6=4E7;4E8=4E9;4EA=4EB;4EC=4ED;4EE=4EF;4F0=4F1;4F2=4F3;4F4=4F5;4F6=4F7;4F8=4F9;4FA=4FB;4FC=4FD;4FE=4FF;500=501;502=503;504=505;506=507;508=509;50A=50B;50C=50D;50E=50F;510=511;" +
        "512=513;514=515;516=517;518=519;51A=51B;51C=51D;51E=51F;520=521;522=523;524=525;526=527;528=529;52A=52B;52C=52D;52E=52F;531=561;532=562;533=563;534=564;535=565;536=566;537=567;538=568;539=569;53A=56A;53B=56B;53C=56C;53D=56D;53E=56E;53F=56F;540=570;541=571;542=572;543=573;544=574;545=575;" +
        "546=576;547=577;548=578;549=579;54A=57A;54B=57B;54C=57C;54D=57D;54E=57E;54F=57F;550=580;551=581;552=582;553=583;554=584;555=585;556=586;587=565,582;10A0=2D00;10A1=2D01;10A2=2D02;10A3=2D03;10A4=2D04;10A5=2D05;10A6=2D06;10A7=2D07;10A8=2D08;10A9=2D09;10AA=2D0A;10AB=2D0B;10AC=2D0C;10AD=2D0D;10AE=2D0E;10AF=2D0F;10B0=2D10;10B1=2D11;" +
        "10B2=2D12;10B3=2D13;10B4=2D14;10B5=2D15;10B6=2D16;10B7=2D17;10B8=2D18;10B9=2D19;10BA=2D1A;10BB=2D1B;10BC=2D1C;10BD=2D1D;10BE=2D1E;10BF=2D1F;10C0=2D20;10C1=2D21;10C2=2D22;10C3=2D23;10C4=2D24;10C5=2D25;10C7=2D27;10CD=2D2D;13F8=13F0;13F9=13F1;13FA=13F2;13FB=13F3;13FC=13F4;13FD=13F5;1C80=432;1C81=434;1C82=43E;1C83=441;1C84=442;1C85=442;1C86=44A;1C87=463;" +
        "1C88=A64B;1C90=10D0;1C91=10D1;1C92=10D2;1C93=10D3;1C94=10D4;1C95=10D5;1C96=10D6;1C97=10D7;1C98=10D8;1C99=10D9;1C9A=10DA;1C9B=10DB;1C9C=10DC;1C9D=10DD;1C9E=10DE;1C9F=10DF;1CA0=10E0;1CA1=10E1;1CA2=10E2;1CA3=10E3;1CA4=10E4;1CA5=10E5;1CA6=10E6;1CA7=10E7;1CA8=10E8;1CA9=10E9;1CAA=10EA;1CAB=10EB;1CAC=10EC;1CAD=10ED;1CAE=10EE;1CAF=10EF;1CB0=10F0;1CB1=10F1;1CB2=10F2;" +
        "1CB3=10F3;1CB4=10F4;1CB5=10F5;1CB6=10F6;1CB7=10F7;1CB8=10F8;1CB9=10F9;1CBA=10FA;1CBD=10FD;1CBE=10FE;1CBF=10FF;1E00=1E01;1E02=1E03;1E04=1E05;1E06=1E07;1E08=1E09;1E0A=1E0B;1E0C=1E0D;1E0E=1E0F;1E10=1E11;1E12=1E13;1E14=1E15;1E16=1E17;1E18=1E19;1E1A=1E1B;1E1C=1E1D;1E1E=1E1F;1E20=1E21;1E22=1E23;1E24=1E25;1E26=1E27;1E28=1E29;1E2A=1E2B;1E2C=1E2D;1E2E=1E2F;1E30=1E31;" +
        "1E32=1E33;1E34=1E35;1E36=1E37;1E38=1E39;1E3A=1E3B;1E3C=1E3D;1E3E=1E3F;1E40=1E41;1E42=1E43;1E44=1E45;1E46=1E47;1E48=1E49;1E4A=1E4B;1E4C=1E4D;1E4E=1E4F;1E50=1E51;1E52=1E53;1E54=1E55;1E56=1E57;1E58=1E59;1E5A=1E5B;1E5C=1E5D;1E5E=1E5F;1E60=1E61;1E62=1E63;1E64=1E65;1E66=1E67;1E68=1E69;1E6A=1E6B;1E6C=1E6D;1E6E=1E6F;1E70=1E71;1E72=1E73;1E74=1E75;1E76=1E77;1E78=1E79;" +
        "1E7A=1E7B;1E7C=1E7D;1E7E=1E7F;1E80=1E81;1E82=1E83;1E84=1E85;1E86=1E87;1E88=1E89;1E8A=1E8B;1E8C=1E8D;1E8E=1E8F;1E90=1E91;1E92=1E93;1E94=1E95;1E96=68,331;1E97=74,308;1E98=77,30A;1E99=79,30A;1E9A=61,2BE;1E9B=1E61;1E9E=73,73;1EA0=1EA1;1EA2=1EA3;1EA4=1EA5;1EA6=1EA7;1EA8=1EA9;1EAA=1EAB;1EAC=1EAD;1EAE=1EAF;1EB0=1EB1;1EB2=1EB3;1EB4=1EB5;1EB6=1EB7;1EB8=1EB9;1EBA=1EBB;1EBC=1EBD;" +
        "1EBE=1EBF;1EC0=1EC1;1EC2=1EC3;1EC4=1EC5;1EC6=1EC7;1EC8=1EC9;1ECA=1ECB;1ECC=1ECD;1ECE=1ECF;1ED0=1ED1;1ED2=1ED3;1ED4=1ED5;1ED6=1ED7;1ED8=1ED9;1EDA=1EDB;1EDC=1EDD;1EDE=1EDF;1EE0=1EE1;1EE2=1EE3;1EE4=1EE5;1EE6=1EE7;1EE8=1EE9;1EEA=1EEB;1EEC=1EED;1EEE=1EEF;1EF0=1EF1;1EF2=1EF3;1EF4=1EF5;1EF6=1EF7;1EF8=1EF9;1EFA=1EFB;1EFC=1EFD;1EFE=1EFF;1F08=1F00;1F09=1F01;1F0A=1F02;" +
        "1F0B=1F03;1F0C=1F04;1F0D=1F05;1F0E=1F06;1F0F=1F07;1F18=1F10;1F19=1F11;1F1A=1F12;1F1B=1F13;1F1C=1F14;1F1D=1F15;1F28=1F20;1F29=1F21;1F2A=1F22;1F2B=1F23;1F2C=1F24;1F2D=1F25;1F2E=1F26;1F2F=1F27;1F38=1F30;1F39=1F31;1F3A=1F32;1F3B=1F33;1F3C=1F34;1F3D=1F35;1F3E=1F36;1F3F=1F37;1F48=1F40;1F49=1F41;1F4A=1F42;1F4B=1F43;1F4C=1F44;1F4D=1F45;1F50=3C5,313;1F52=3C5,313,300;1F54=3C5,313,301;" +
        "1F56=3C5,313,342;1F59=1F51;1F5B=1F53;1F5D=1F55;1F5F=1F57;1F68=1F60;1F69=1F61;1F6A=1F62;1F6B=1F63;1F6C=1F64;1F6D=1F65;1F6E=1F66;1F6F=1F67;1F80=1F00,3B9;1F81=1F01,3B9;1F82=1F02,3B9;1F83=1F03,3B9;1F84=1F04,3B9;1F85=1F05,3B9;1F86=1F06,3B9;1F87=1F07,3B9;1F88=1F00,3B9;1F89=1F01,3B9;1F8A=1F02,3B9;1F8B=1F03,3B9;1F8C=1F04,3B9;1F8D=1F05,3B9;1F8E=1F06,3B9;1F8F=1F07,3B9;1F90=1F20,3B9;1F91=1F21,3B9;1F92=1F22,3B9;1F93=1F23,3B9;1F94=1F24,3B9;1F95=1F25,3B9;1F96=1F26,3B9;" +
        "1F97=1F27,3B9;1F98=1F20,3B9;1F99=1F21,3B9;1F9A=1F22,3B9;1F9B=1F23,3B9;1F9C=1F24,3B9;1F9D=1F25,3B9;1F9E=1F26,3B9;1F9F=1F27,3B9;1FA0=1F60,3B9;1FA1=1F61,3B9;1FA2=1F62,3B9;1FA3=1F63,3B9;1FA4=1F64,3B9;1FA5=1F65,3B9;1FA6=1F66,3B9;1FA7=1F67,3B9;1FA8=1F60,3B9;1FA9=1F61,3B9;1FAA=1F62,3B9;1FAB=1F63,3B9;1FAC=1F64,3B9;1FAD=1F65,3B9;1FAE=1F66,3B9;1FAF=1F67,3B9;1FB2=1F70,3B9;1FB3=3B1,3B9;1FB4=3AC,3B9;1FB6=3B1,342;1FB7=3B1,342,3B9;1FB8=1FB0;1FB9=1FB1;1FBA=1F70;1FBB=1F71;1FBC=3B1,3B9;1FBE=3B9;" +
        "1FC2=1F74,3B9;1FC3=3B7,3B9;1FC4=3AE,3B9;1FC6=3B7,342;1FC7=3B7,342,3B9;1FC8=1F72;1FC9=1F73;1FCA=1F74;1FCB=1F75;1FCC=3B7,3B9;1FD2=3B9,308,300;1FD3=3B9,308,301;1FD6=3B9,342;1FD7=3B9,308,342;1FD8=1FD0;1FD9=1FD1;1FDA=1F76;1FDB=1F77;1FE2=3C5,308,300;1FE3=3C5,308,301;1FE4=3C1,313;1FE6=3C5,342;1FE7=3C5,308,342;1FE8=1FE0;1FE9=1FE1;1FEA=1F7A;1FEB=1F7B;1FEC=1FE5;1FF2=1F7C,3B9;1FF3=3C9,3B9;1FF4=3CE,3B9;1FF6=3C9,342;1FF7=3C9,342,3B9;1FF8=1F78;1FF9=1F79;1FFA=1F7C;" +
        "1FFB=1F7D;1FFC=3C9,3B9;2126=3C9;212A=6B;212B=E5;2132=214E;2160=2170;2161=2171;2162=2172;2163=2173;2164=2174;2165=2175;2166=2176;2167=2177;2168=2178;2169=2179;216A=217A;216B=217B;216C=217C;216D=217D;216E=217E;216F=217F;2183=2184;24B6=24D0;24B7=24D1;24B8=24D2;24B9=24D3;24BA=24D4;24BB=24D5;24BC=24D6;24BD=24D7;24BE=24D8;24BF=24D9;24C0=24DA;24C1=24DB;24C2=24DC;" +
        "24C3=24DD;24C4=24DE;24C5=24DF;24C6=24E0;24C7=24E1;24C8=24E2;24C9=24E3;24CA=24E4;24CB=24E5;24CC=24E6;24CD=24E7;24CE=24E8;24CF=24E9;2C00=2C30;2C01=2C31;2C02=2C32;2C03=2C33;2C04=2C34;2C05=2C35;2C06=2C36;2C07=2C37;2C08=2C38;2C09=2C39;2C0A=2C3A;2C0B=2C3B;2C0C=2C3C;2C0D=2C3D;2C0E=2C3E;2C0F=2C3F;2C10=2C40;2C11=2C41;2C12=2C42;2C13=2C43;2C14=2C44;2C15=2C45;2C16=2C46;" +
        "2C17=2C47;2C18=2C48;2C19=2C49;2C1A=2C4A;2C1B=2C4B;2C1C=2C4C;2C1D=2C4D;2C1E=2C4E;2C1F=2C4F;2C20=2C50;2C21=2C51;2C22=2C52;2C23=2C53;2C24=2C54;2C25=2C55;2C26=2C56;2C27=2C57;2C28=2C58;2C29=2C59;2C2A=2C5A;2C2B=2C5B;2C2C=2C5C;2C2D=2C5D;2C2E=2C5E;2C2F=2C5F;2C60=2C61;2C62=26B;2C63=1D7D;2C64=27D;2C67=2C68;2C69=2C6A;2C6B=2C6C;2C6D=251;2C6E=271;2C6F=250;2C70=252;" +
        "2C72=2C73;2C75=2C76;2C7E=23F;2C7F=240;2C80=2C81;2C82=2C83;2C84=2C85;2C86=2C87;2C88=2C89;2C8A=2C8B;2C8C=2C8D;2C8E=2C8F;2C90=2C91;2C92=2C93;2C94=2C95;2C96=2C97;2C98=2C99;2C9A=2C9B;2C9C=2C9D;2C9E=2C9F;2CA0=2CA1;2CA2=2CA3;2CA4=2CA5;2CA6=2CA7;2CA8=2CA9;2CAA=2CAB;2CAC=2CAD;2CAE=2CAF;2CB0=2CB1;2CB2=2CB3;2CB4=2CB5;2CB6=2CB7;2CB8=2CB9;2CBA=2CBB;2CBC=2CBD;2CBE=2CBF;" +
        "2CC0=2CC1;2CC2=2CC3;2CC4=2CC5;2CC6=2CC7;2CC8=2CC9;2CCA=2CCB;2CCC=2CCD;2CCE=2CCF;2CD0=2CD1;2CD2=2CD3;2CD4=2CD5;2CD6=2CD7;2CD8=2CD9;2CDA=2CDB;2CDC=2CDD;2CDE=2CDF;2CE0=2CE1;2CE2=2CE3;2CEB=2CEC;2CED=2CEE;2CF2=2CF3;A640=A641;A642=A643;A644=A645;A646=A647;A648=A649;A64A=A64B;A64C=A64D;A64E=A64F;A650=A651;A652=A653;A654=A655;A656=A657;A658=A659;A65A=A65B;A65C=A65D;" +
        "A65E=A65F;A660=A661;A662=A663;A664=A665;A666=A667;A668=A669;A66A=A66B;A66C=A66D;A680=A681;A682=A683;A684=A685;A686=A687;A688=A689;A68A=A68B;A68C=A68D;A68E=A68F;A690=A691;A692=A693;A694=A695;A696=A697;A698=A699;A69A=A69B;A722=A723;A724=A725;A726=A727;A728=A729;A72A=A72B;A72C=A72D;A72E=A72F;A732=A733;A734=A735;A736=A737;A738=A739;A73A=A73B;A73C=A73D;A73E=A73F;" +
        "A740=A741;A742=A743;A744=A745;A746=A747;A748=A749;A74A=A74B;A74C=A74D;A74E=A74F;A750=A751;A752=A753;A754=A755;A756=A757;A758=A759;A75A=A75B;A75C=A75D;A75E=A75F;A760=A761;A762=A763;A764=A765;A766=A767;A768=A769;A76A=A76B;A76C=A76D;A76E=A76F;A779=A77A;A77B=A77C;A77D=1D79;A77E=A77F;A780=A781;A782=A783;A784=A785;A786=A787;A78B=A78C;A78D=265;A790=A791;A792=A793;" +
        "A796=A797;A798=A799;A79A=A79B;A79C=A79D;A79E=A79F;A7A0=A7A1;A7A2=A7A3;A7A4=A7A5;A7A6=A7A7;A7A8=A7A9;A7AA=266;A7AB=25C;A7AC=261;A7AD=26C;A7AE=26A;A7B0=29E;A7B1=287;A7B2=29D;A7B3=AB53;A7B4=A7B5;A7B6=A7B7;A7B8=A7B9;A7BA=A7BB;A7BC=A7BD;A7BE=A7BF;A7C0=A7C1;A7C2=A7C3;A7C4=A794;A7C5=282;A7C6=1D8E;A7C7=A7C8;A7C9=A7CA;A7D0=A7D1;A7D6=A7D7;A7D8=A7D9;A7F5=A7F6;" +
        "AB70=13A0;AB71=13A1;AB72=13A2;AB73=13A3;AB74=13A4;AB75=13A5;AB76=13A6;AB77=13A7;AB78=13A8;AB79=13A9;AB7A=13AA;AB7B=13AB;AB7C=13AC;AB7D=13AD;AB7E=13AE;AB7F=13AF;AB80=13B0;AB81=13B1;AB82=13B2;AB83=13B3;AB84=13B4;AB85=13B5;AB86=13B6;AB87=13B7;AB88=13B8;AB89=13B9;AB8A=13BA;AB8B=13BB;AB8C=13BC;AB8D=13BD;AB8E=13BE;AB8F=13BF;AB90=13C0;AB91=13C1;AB92=13C2;AB93=13C3;" +
        "AB94=13C4;AB95=13C5;AB96=13C6;AB97=13C7;AB98=13C8;AB99=13C9;AB9A=13CA;AB9B=13CB;AB9C=13CC;AB9D=13CD;AB9E=13CE;AB9F=13CF;ABA0=13D0;ABA1=13D1;ABA2=13D2;ABA3=13D3;ABA4=13D4;ABA5=13D5;ABA6=13D6;ABA7=13D7;ABA8=13D8;ABA9=13D9;ABAA=13DA;ABAB=13DB;ABAC=13DC;ABAD=13DD;ABAE=13DE;ABAF=13DF;ABB0=13E0;ABB1=13E1;ABB2=13E2;ABB3=13E3;ABB4=13E4;ABB5=13E5;ABB6=13E6;ABB7=13E7;" +
        "ABB8=13E8;ABB9=13E9;ABBA=13EA;ABBB=13EB;ABBC=13EC;ABBD=13ED;ABBE=13EE;ABBF=13EF;FB00=66,66;FB01=66,69;FB02=66,6C;FB03=66,66,69;FB04=66,66,6C;FB05=73,74;FB06=73,74;FB13=574,576;FB14=574,565;FB15=574,56B;FB16=57E,576;FB17=574,56D;FF21=FF41;FF22=FF42;FF23=FF43;FF24=FF44;FF25=FF45;FF26=FF46;FF27=FF47;FF28=FF48;FF29=FF49;FF2A=FF4A;FF2B=FF4B;FF2C=FF4C;FF2D=FF4D;FF2E=FF4E;FF2F=FF4F;FF30=FF50;" +
        "FF31=FF51;FF32=FF52;FF33=FF53;FF34=FF54;FF35=FF55;FF36=FF56;FF37=FF57;FF38=FF58;FF39=FF59;FF3A=FF5A;10400=10428;10401=10429;10402=1042A;10403=1042B;10404=1042C;10405=1042D;10406=1042E;10407=1042F;10408=10430;10409=10431;1040A=10432;1040B=10433;1040C=10434;1040D=10435;1040E=10436;1040F=10437;10410=10438;10411=10439;10412=1043A;10413=1043B;10414=1043C;10415=1043D;10416=1043E;10417=1043F;10418=10440;10419=10441;" +
        "1041A=10442;1041B=10443;1041C=10444;1041D=10445;1041E=10446;1041F=10447;10420=10448;10421=10449;10422=1044A;10423=1044B;10424=1044C;10425=1044D;10426=1044E;10427=1044F;104B0=104D8;104B1=104D9;104B2=104DA;104B3=104DB;104B4=104DC;104B5=104DD;104B6=104DE;104B7=104DF;104B8=104E0;104B9=104E1;104BA=104E2;104BB=104E3;104BC=104E4;104BD=104E5;104BE=104E6;104BF=104E7;104C0=104E8;104C1=104E9;104C2=104EA;104C3=104EB;104C4=104EC;104C5=104ED;" +
        "104C6=104EE;104C7=104EF;104C8=104F0;104C9=104F1;104CA=104F2;104CB=104F3;104CC=104F4;104CD=104F5;104CE=104F6;104CF=104F7;104D0=104F8;104D1=104F9;104D2=104FA;104D3=104FB;10570=10597;10571=10598;10572=10599;10573=1059A;10574=1059B;10575=1059C;10576=1059D;10577=1059E;10578=1059F;10579=105A0;1057A=105A1;1057C=105A3;1057D=105A4;1057E=105A5;1057F=105A6;10580=105A7;10581=105A8;10582=105A9;10583=105AA;10584=105AB;10585=105AC;10586=105AD;" +
        "10587=105AE;10588=105AF;10589=105B0;1058A=105B1;1058C=105B3;1058D=105B4;1058E=105B5;1058F=105B6;10590=105B7;10591=105B8;10592=105B9;10594=105BB;10595=105BC;10C80=10CC0;10C81=10CC1;10C82=10CC2;10C83=10CC3;10C84=10CC4;10C85=10CC5;10C86=10CC6;10C87=10CC7;10C88=10CC8;10C89=10CC9;10C8A=10CCA;10C8B=10CCB;10C8C=10CCC;10C8D=10CCD;10C8E=10CCE;10C8F=10CCF;10C90=10CD0;10C91=10CD1;10C92=10CD2;10C93=10CD3;10C94=10CD4;10C95=10CD5;10C96=10CD6;" +
        "10C97=10CD7;10C98=10CD8;10C99=10CD9;10C9A=10CDA;10C9B=10CDB;10C9C=10CDC;10C9D=10CDD;10C9E=10CDE;10C9F=10CDF;10CA0=10CE0;10CA1=10CE1;10CA2=10CE2;10CA3=10CE3;10CA4=10CE4;10CA5=10CE5;10CA6=10CE6;10CA7=10CE7;10CA8=10CE8;10CA9=10CE9;10CAA=10CEA;10CAB=10CEB;10CAC=10CEC;10CAD=10CED;10CAE=10CEE;10CAF=10CEF;10CB0=10CF0;10CB1=10CF1;10CB2=10CF2;118A0=118C0;118A1=118C1;118A2=118C2;118A3=118C3;118A4=118C4;118A5=118C5;118A6=118C6;118A7=118C7;" +
        "118A8=118C8;118A9=118C9;118AA=118CA;118AB=118CB;118AC=118CC;118AD=118CD;118AE=118CE;118AF=118CF;118B0=118D0;118B1=118D1;118B2=118D2;118B3=118D3;118B4=118D4;118B5=118D5;118B6=118D6;118B7=118D7;118B8=118D8;118B9=118D9;118BA=118DA;118BB=118DB;118BC=118DC;118BD=118DD;118BE=118DE;118BF=118DF;16E40=16E60;16E41=16E61;16E42=16E62;16E43=16E63;16E44=16E64;16E45=16E65;16E46=16E66;16E47=16E67;16E48=16E68;16E49=16E69;16E4A=16E6A;16E4B=16E6B;" +
        "16E4C=16E6C;16E4D=16E6D;16E4E=16E6E;16E4F=16E6F;16E50=16E70;16E51=16E71;16E52=16E72;16E53=16E73;16E54=16E74;16E55=16E75;16E56=16E76;16E57=16E77;16E58=16E78;16E59=16E79;16E5A=16E7A;16E5B=16E7B;16E5C=16E7C;16E5D=16E7D;16E5E=16E7E;16E5F=16E7F;1E900=1E922;1E901=1E923;1E902=1E924;1E903=1E925;1E904=1E926;1E905=1E927;1E906=1E928;1E907=1E929;1E908=1E92A;1E909=1E92B;1E90A=1E92C;1E90B=1E92D;1E90C=1E92E;1E90D=1E92F;1E90E=1E930;1E90F=1E931;" +
        "1E910=1E932;1E911=1E933;1E912=1E934;1E913=1E935;1E914=1E936;1E915=1E937;1E916=1E938;1E917=1E939;1E918=1E93A;1E919=1E93B;1E91A=1E93C;1E91B=1E93D;1E91C=1E93E;1E91D=1E93F;1E91E=1E940;1E91F=1E941;1E920=1E942;1E921=1E943";

    private static readonly Dictionary<int, string> Dobras = Tabela.Split(';').ToDictionary(
        item => Convert.ToInt32(item.Substring(0, item.IndexOf('=')), 16),
        item => string.Concat(item.Substring(item.IndexOf('=') + 1).Split(',')
            .Select(dobra => char.ConvertFromUtf32(Convert.ToInt32(dobra, 16)))));

    private static bool Espaco(int codigo) =>
        codigo is >= 0x09 and <= 0x0D or >= 0x1C and <= 0x20 or 0x85 or 0xA0 or 0x1680
            or >= 0x2000 and <= 0x200A or 0x2028 or 0x2029 or 0x202F or 0x205F or 0x3000;

    internal static string Normalizar(string texto)
    {
        if (texto == null) return null;
        var resposta = new System.Text.StringBuilder(texto.Length);
        bool separar = false;
        for (int i = 0; i < texto.Length; i++)
        {
            int tamanho = char.IsSurrogatePair(texto, i) ? 2 : 1;
            int codigo = tamanho == 2 ? char.ConvertToUtf32(texto, i) : texto[i];
            if (Espaco(codigo))
            {
                separar = resposta.Length > 0;
                continue;
            }
            if (separar) resposta.Append(' ');
            separar = false;
            if (Dobras.TryGetValue(codigo, out var dobra)) resposta.Append(dobra);
            else resposta.Append(texto, i, tamanho);
            i += tamanho - 1;
        }
        return resposta.ToString();
    }
}

internal sealed class ApresentadorDinamico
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

    internal ApresentadorDinamico(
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

    private static ApresentadorDinamico Apresentador(string npc) => npc switch
    {
        MissoesCollege.Recepcao => Buscar<RecepcionistCollegeNPC>()?.ApresentadorCollege(),
        MissoesCollege.Secretaria => Buscar<SecretaryCollegeNPC>()?.ApresentadorCollege(),
        _ => null
    };

    internal static bool PodeAtender(InteracaoNPC npc) =>
        CheckpointDinamicoEditor.Ativo is not { College: true } piloto || piloto.AtorMultiplosNpcs == npc.CheckpointNpcKey;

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

            var ator = Apresentador(piloto.AtorMultiplosNpcs ?? MissoesCollege.Secretaria);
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

    internal static async Task Atender(CheckpointDinamicoEditor piloto, ApresentadorDinamico ator, bool retomada)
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
internal static class RoteiroAirportDinamico
{
    private const string InicioCheckin = "airport.checkin.start";
    private const string FimInfo = "airport.info.finished";
    private const string PrepararPortao = "airport.gate.prepare";
    private const string EsperarPortao = "airport.gate.wait";
    private const string Revisao = "airport.review";
    private const string Info = "airport_info_npc";
    private const string Checkin = "checkin_npc";
    private const string Cenario = "Airport";

    private static T Buscar<T>() where T : UnityEngine.Object =>
        UnityEngine.Object.FindAnyObjectByType<T>(UnityEngine.FindObjectsInactive.Include);

    private static ApresentadorDinamico Apresentador(string npc) => npc switch
    {
        Info => Buscar<AirportInfoNPC>()?.ApresentadorAirport(),
        Checkin => Buscar<checkinNPC>()?.ApresentadorAirport(),
        _ => null
    };

    internal static bool PodeAtender(InteracaoNPC npc) =>
        CheckpointDinamicoEditor.Ativo is not { Airport: true } piloto ||
        piloto.AtorMultiplosNpcs == npc.CheckpointNpcKey;

    internal static async Task Retomar()
    {
        if (CheckpointDinamicoEditor.Ativo is not { Airport: true } piloto) return;
        var snapshot = (JObject)piloto.Estado?["snapshot"];
        int visita = SessaoCenario.Atual.Versao;
        try
        {
            if ((string)snapshot?["cursor"] == InicioCheckin)
            {
                RestaurarMissoes(piloto, snapshot, visita);
                RestaurarPose(snapshot);
                return;
            }

            var ator = Apresentador(piloto.AtorMultiplosNpcs ?? Checkin);
            if (ator == null || ator.Npc == null)
                throw new InvalidOperationException("NPC do checkpoint do Airport indisponível.");
            await ator.Npc.ExecutarRoteiroRetomado(visita, () => Atender(piloto, ator, true),
                atendimentoConcluido: () => Marco(piloto.Estado?["snapshot"] as JObject,
                    ator.Npc.CheckpointNpcKey == Info ? FimInfo : "airport.checkin.finished"));
        }
        catch (OperationCanceledException) { }
        catch (Exception erro)
        {
            CheckpointJogo.DiagnosticarFalha("Airport dynamic pilot", erro, null);
        }
    }

    private static bool Marco(JObject snapshot, string id) => (bool?)snapshot?["missions"]?[id] == true;

    private static void RestaurarPose(JObject snapshot)
    {
        var selecao = Buscar<ModalSelecaoCenario>();
        if (selecao == null) return;
        var pose = snapshot["pose"] as JObject;
        if (pose == null && Marco(snapshot, "airport.gate.reached"))
        {
            var checkin = Buscar<checkinNPC>();
            if (checkin != null && checkin.PontoPortaoPiloto is { } portao && portao != null
                && selecao.RestaurarPertoDaReferencia(portao))
                return;
        }
        CheckpointJogo.AplicarPoseDaRetomada(selecao, pose, Cenario, false, null);
    }

    private static void Emitir(string tipo, string alvo) => MissionManager.Instance?.RegistrarEvento(tipo, alvo);

    private static void EventoDaEtapa(string id, string npc, int visita)
    {
        switch (id)
        {
            case "airport.info.start":
            case InicioCheckin:
                Emitir("npc_interagido", npc);
                break;
            case FimInfo:
            case "airport.checkin.finished":
                Emitir("conversa_encerrada", npc);
                if (npc == Info) Buscar<AirportInfoNPC>()?.RetomarAposOrientacoesCheckpoint(visita);
                break;
            default:
                const string evento = "airport.event.";
                const string exercicio = "airport.exercise.";
                if (id.StartsWith(evento, StringComparison.Ordinal))
                    Emitir("marco_fluxo", id.Substring(evento.Length));
                else if (id.StartsWith(exercicio, StringComparison.Ordinal))
                {
                    var partes = id.Substring(exercicio.Length).Split('.');
                    Emitir("exercicio_encerrado", $"{npc}/{partes[0]}/{partes[1]}");
                }
                break;
        }
    }

    private static void RestaurarMissoes(CheckpointDinamicoEditor piloto, JObject snapshot, int visita)
    {
        foreach (var passo in (JArray)piloto.Manifesto["steps"])
        {
            string id = (string)passo["step_id"];
            if ((string)passo["kind"] == "action" && Marco(snapshot, id))
                EventoDaEtapa(id, (string)passo["npc"], visita);
        }

        if (Marco(snapshot, "airport.card.read"))
            Emitir("cartao_embarque_consultado", "cartao_embarque");
        if (Marco(snapshot, "airport.gate.reached"))
            Emitir("permanencia_confirmada", SessaoCenario.Atual.Nivel switch
            {
                "A1" => "portao_12",
                "A1-A2" or "A2" => "portao_18",
                _ => "portao_24"
            });
    }

    internal static async Task Atender(CheckpointDinamicoEditor piloto, ApresentadorDinamico ator, bool retomada)
    {
        var sessao = SessaoCenario.Atual;
        int visita = sessao.Versao;
        using var vida = CancellationTokenSource.CreateLinkedTokenSource(piloto.Token, ator.Npc.destroyCancellationToken);
        var token = vida.Token;
        string npc = ator.Npc.CheckpointNpcKey;
        var checkin = ator.Npc as checkinNPC;
        var pendentes = new List<Task>();
        void Validar()
        {
            token.ThrowIfCancellationRequested();
            if (ator.Npc == null || !sessao.Permite(Cenario, visita))
                throw new OperationCanceledException();
        }
        void RegistrarMarco(string tipo) =>
            pendentes.Add(piloto.Registrar(new JObject { ["kind"] = tipo, ["step_id"] = EsperarPortao }, token));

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
            if (revisao == null) throw new InvalidOperationException("Revisão do Airport indisponível.");
            void Barra() => ProgressoNivelManager.Instance?.AtualizarVisual(piloto.Aproveitamento(avaliacao));
            var ultimaFala = ((JArray)piloto.Manifesto["steps"]).TakeWhile(p => (string)p["step_id"] != cursor)
                .LastOrDefault(p => (string)p["npc"] == npc && (string)p["kind"] == "line");
            string contextoExercicio = ultimaFala == null ? null : Contexto((string)ultimaFala["text"]);

            if (retomada) RestaurarMissoes(piloto, snapshot, visita);
            if (checkin != null && Marco(snapshot, PrepararPortao) && cursor != EsperarPortao && cursor != Revisao)
                checkin.PrepararPortaoPiloto(false);

            GameProgress.EstaEmDialogo = true;
            ator.Travar();
            if (retomada)
            {
                if (cursor is EsperarPortao or Revisao || cursor == "airport.card.available")
                    RestaurarPose(snapshot);
                else
                {
                    Buscar<ModalSelecaoCenario>()?.PosicionarJuntoAoNpcCheckpoint(ator.Npc);
                    await ator.Enquadrar();
                }
            }
            Validar();

            var acoes = new Dictionary<string, Func<Task>>();
            foreach (var passo in (JArray)piloto.Manifesto["steps"])
            {
                if ((string)passo["kind"] != "action") continue;
                string id = (string)passo["step_id"];
                string dono = (string)passo["npc"];
                acoes[id] = () =>
                {
                    EventoDaEtapa(id, dono, visita);
                    if (id == PrepararPortao) checkin.PrepararPortaoPiloto(false);
                    return Task.CompletedTask;
                };
            }
            acoes[EsperarPortao] = async () =>
            {
                var atual = (JObject)piloto.Estado["snapshot"];
                checkin.MarcoFisicoAirport += RegistrarMarco;
                try
                {
                    checkin.PrepararEmbarquePiloto(Marco(atual, "airport.card.read"),
                        Marco(atual, "airport.gate.reached"), Marco(atual, PrepararPortao));
                    ator.Limpar();
                    GameProgress.EstaEmDialogo = false;
                    ator.Liberar();
                    while (!checkin.EmbarquePilotoConcluido)
                    {
                        Validar();
                        foreach (var tarefa in pendentes)
                            if (tarefa.IsCompleted) await tarefa;
                        await Task.Yield();
                    }
                    await Task.WhenAll(pendentes);
                    Validar();
                    await piloto.SalvarManual(token, reprocessarPendente: false);
                    Validar();
                    GameProgress.EstaEmDialogo = true;
                    ator.Travar();
                }
                finally
                {
                    if (checkin != null) checkin.MarcoFisicoAirport -= RegistrarMarco;
                }
            };
            acoes[Revisao] = () => revisao.ApresentarRevisaoDinamicaEmTeste(ator.Npc, ator.Modal,
                ator.Legenda, avaliacao, Barra, token, piloto, id => Apresentador(roteiro.NpcDaEtapa(id)));

            revisao.IniciarCenario(Cenario);
            Barra();
            await roteiro.ExecutarTrecho(async (id, fala) =>
            {
                Validar();
                contextoExercicio = fala;
                await ator.Falar(fala, false);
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
                if (id == Revisao)
                {
                    await piloto.ContinuarTrilha(token);
                    return;
                }

                if ((string)piloto.Estado?["snapshot"]?["cursor"] == id)
                    await piloto.Registrar(new JObject { ["kind"] = "advance", ["step_id"] = id }, token);
                if (id == FimInfo)
                    await piloto.SalvarManual(token, reprocessarPendente: false);
            }, pararDepois: id => id == FimInfo);
        }
        catch (Exception erro) when (!retomada && erro is not OperationCanceledException)
        {
            CheckpointJogo.DiagnosticarFalha("Airport dynamic pilot", erro, ator.Npc);
            throw new OperationCanceledException("Atendimento interrompido.", erro);
        }
        finally
        {
            if (ator.Npc != null && sessao.Permite(Cenario, visita) && CheckpointJogo.Instance == null)
            {
                ator.Limpar();
                if (ator.Modal != null) ator.Modal.Fechar();
                GameProgress.EstaEmDialogo = false;
                ator.Liberar();
            }
        }
    }
}

internal static class RoteiroMarketDinamico
{
    private const string Shop = "market.shop";
    private const string Exit = "market.exit";
    private const string Review = "market.review";
    private const string Association = "exercise.cashier_npc.checkout_vocabulary.1";
    private const string Bakery = "bakery_npc";
    private const string Shelf = "shelf_npc";
    private const string Cashier = "cashier_npc";

    private static T Buscar<T>() where T : UnityEngine.Object =>
        UnityEngine.Object.FindAnyObjectByType<T>(UnityEngine.FindObjectsInactive.Include);

    private static ApresentadorDinamico Apresentador(string npc) => npc switch
    {
        Bakery => Buscar<BakeryNPC>()?.ApresentadorMarket(),
        Shelf => Buscar<ShelfNPC>()?.ApresentadorMarket(),
        Cashier => Buscar<CashierNPC>()?.ApresentadorMarket(),
        _ => null
    };

    private static string Prefixo(string npc) => npc switch
    {
        Bakery => "market.bakery", Shelf => "market.shelf", Cashier => "market.cashier", _ => null
    };

    internal static string Inicio(string npc) => Prefixo(npc) + ".start";

    internal static string Total(string nivel) => nivel switch
    {
        "A1" => "10", "A1-A2" => "12.75", "A2" => "14.5", "A2-B1" => "18.4", "B1" => "16.75",
        _ => throw new InvalidDataException("Nível do Market inválido.")
    };

    internal static string Contextualizar(string texto, JObject snapshot) => texto?
        .Replace("{{greeting}}", (string)snapshot["greeting"] ?? "")
        .Replace("{{total}}", (string)snapshot["total"] ?? "");

    internal static bool PassoComPoseLivre(string id) =>
        id is Shop or Exit or Association or Review || id?.StartsWith("market.shelf.route.", StringComparison.Ordinal) == true;

    private static bool Marco(JObject estado, string chave) => (bool?)estado?["missions"]?[chave] == true;

    private static void Emitir(string tipo, string alvo) => MissionManager.Instance?.RegistrarEventoMarket(tipo, alvo);

    internal static bool PodeAtender(InteracaoNPC ator)
    {
        if (CheckpointDinamicoEditor.Ativo is not { Market: true } piloto) return true;
        var snapshot = piloto.Estado?["snapshot"] as JObject;
        string cursor = (string)snapshot?["cursor"];
        string npc = ator.CheckpointNpcKey;
        if (cursor == Shop)
            return Marco(snapshot, "market.basket") && !Marco(snapshot, Inicio(npc))
                && (npc != Cashier || (Marco(snapshot, "market.bakery.finished") && Marco(snapshot, "market.shelf.finished")
                    && ProdutoManager.Instance?.ProdutosObrigatoriosPegos() == true));
        return cursor != null && cursor is not (Exit or Association or Review) && piloto.AtorMultiplosNpcs == npc
            && !Marco(snapshot, Prefixo(npc) + ".finished");
    }

    internal static async void RegistrarCesta(string cesta)
    {
        if (CheckpointDinamicoEditor.Ativo is not { Market: true } piloto || cesta == null) return;
        try
        {
            if (piloto.Estado == null)
            {
                var caixa = Apresentador(Cashier);
                if (caixa == null) throw new InvalidOperationException("Caixa do Market indisponível.");
                await piloto.Registrar(new JObject { ["kind"] = "start", ["greeting"] = caixa.Saudacao },
                    piloto.Token, aguardarServidor: !piloto.TemManifesto);
            }
            await piloto.Registrar(new JObject { ["kind"] = "market_basket", ["step_id"] = Shop, ["basket"] = cesta }, piloto.Token);
        }
        catch (OperationCanceledException) { }
        catch (Exception erro) { CheckpointJogo.DiagnosticarFalha("Market dynamic basket", erro, null); }
    }

    internal static void RegistrarProduto(TipoProdutoMercado produto)
    {
        if (CheckpointDinamicoEditor.Ativo is { Market: true } piloto)
            RegistrarInteracao(piloto, new JObject
            {
                ["kind"] = "market_product", ["step_id"] = "market.shelf.release", ["product"] = (int)produto
            });
    }

    internal static void RegistrarSacola()
    {
        if (CheckpointDinamicoEditor.Ativo is { Market: true } piloto)
            RegistrarInteracao(piloto, new JObject { ["kind"] = "market_bag", ["step_id"] = Exit });
    }

    private static async void RegistrarInteracao(CheckpointDinamicoEditor piloto, JObject evento)
    {
        try { await piloto.Registrar(evento, piloto.Token); }
        catch (OperationCanceledException) { }
        catch (Exception erro) { CheckpointJogo.DiagnosticarFalha("Market dynamic interaction", erro, null); }
    }

    internal static async Task Retomar()
    {
        if (CheckpointDinamicoEditor.Ativo is not { Market: true } piloto) return;
        var snapshot = piloto.Estado?["snapshot"] as JObject;
        var cursor = (string)snapshot?["cursor"];
        int visita = SessaoCenario.Atual.Versao;
        try
        {
            RestaurarMundo(snapshot, (string)piloto.Manifesto["level"]);
            if (cursor is Shop or Exit)
            {
                RestaurarPose(snapshot, cursor);
                return;
            }
            var ator = Apresentador(piloto.AtorMultiplosNpcs ?? Cashier);
            if (ator == null || ator.Npc == null)
                throw new InvalidOperationException("NPC do checkpoint do Market indisponível.");
            await ator.Npc.ExecutarRoteiroRetomado(visita, () => Atender(piloto, ator, true),
                atendimentoConcluido: () => Marco(piloto.Estado?["snapshot"] as JObject, Prefixo(ator.Npc.CheckpointNpcKey) + ".finished"));
        }
        catch (OperationCanceledException) { }
        catch (Exception erro) { CheckpointJogo.DiagnosticarFalha("Market dynamic pilot", erro, null); }
    }

    private static void RestaurarPose(JObject snapshot, string cursor)
    {
        var selecao = Buscar<ModalSelecaoCenario>();
        if (selecao == null) return;
        var pose = snapshot["pose"] as JObject;
        if (pose == null && cursor is Association or Review)
        {
            var porta = Buscar<PortaAutomatica>();
            if (porta != null && porta.pontoForaMercado != null && selecao.RestaurarPertoDaReferencia(porta.pontoForaMercado))
                return;
        }
        if (pose != null)
            CheckpointJogo.AplicarPoseDaRetomada(selecao, pose, "Market", false, null);
    }

    private static void RestaurarMundo(JObject snapshot, string nivel)
    {
        if (snapshot == null) return;
        var progresso = GameProgress.Instance;
        if (progresso == null) throw new InvalidOperationException("Estado do Market indisponível.");
        var caixa = Buscar<CashierNPC>();
        var shelf = Buscar<ShelfNPC>();
        var bakery = Buscar<BakeryNPC>();
        if (caixa == null || shelf == null || bakery == null)
            throw new InvalidOperationException("NPCs do Market indisponíveis.");

        if (Marco(snapshot, "market.basket"))
        {
            Buscar<RaioCentralInteracao>()?.RestaurarCestaColetada((string)snapshot["market_basket"]);
            Emitir("marco_fluxo", "cesta_coletada");
        }
        foreach (string npc in new[] { Bakery, Shelf })
        {
            if (Marco(snapshot, Inicio(npc))) Emitir("npc_interagido", npc);
            if (Marco(snapshot, Prefixo(npc) + ".finished")) Emitir("conversa_encerrada", npc);
        }
        bakery.AtualizarVisita();
        foreach (var id in new[] { "breadLoaf", "cake", "sandwich", "sourdough" })
            if (Marco(snapshot, "market.bakery.pickup." + id))
                bakery.RestaurarProdutoPiloto(id);

        int paradas = Marco(snapshot, "market.shelf.route.2") ? 2 : Marco(snapshot, "market.shelf.route.1") ? 1 : 0;
        if (paradas > 0)
        {
            shelf.RestaurarParadasPiloto(paradas);
            Emitir("marco_fluxo", "rota_prateleiras_iniciada");
            if (paradas == (nivel == "B1" ? 1 : 2))
                Emitir("marco_fluxo", "rota_prateleiras_concluida");
        }
        if (Marco(snapshot, "market.shelf.release"))
        {
            Emitir("marco_fluxo", "produtos_liberados");
            if (ProdutoManager.Instance?.RestaurarInventarioCheckpoint(nivel, (int?)snapshot["market_inventory"] ?? 0) != true)
                throw new InvalidOperationException("Inventário do Market indisponível.");
            if (ProdutoManager.Instance.ProdutosObrigatoriosPegos())
                Emitir("marco_fluxo", "produtos_obrigatorios_coletados");
        }
        progresso.falouPadaria = Marco(snapshot, "market.bakery.finished");
        progresso.falouAtendente = Marco(snapshot, "market.shelf.finished");
        if (Marco(snapshot, "market.cashier.start")) Emitir("npc_interagido", Cashier);
        bool terminouCaixa = Marco(snapshot, "market.cashier.finished");
        if (terminouCaixa)
        {
            Emitir("conversa_encerrada", Cashier);
            Emitir("marco_fluxo", "sacola_liberada");
        }
        bool pegouSacola = Marco(snapshot, "market.bag");
        caixa.RestaurarCaixaPiloto(Marco(snapshot, "market.cashier.counter"),
            Marco(snapshot, "market.cashier.chocolate"), terminouCaixa, pegouSacola);
        if (pegouSacola) Emitir("marco_fluxo", "sacola_coletada");
        if (Marco(snapshot, Exit)) Emitir("marco_fluxo", "saida_market");
    }

    internal static async Task<bool> EncerrarNaSaida(CheckpointDinamicoEditor piloto, CashierNPC caixa)
    {
        try
        {
            await piloto.SalvarManual(piloto.Token, reprocessarPendente: false);
            var snapshot = piloto.Estado?["snapshot"] as JObject;
            if ((string)snapshot?["cursor"] != Exit || !Marco(snapshot, "market.bag"))
                return false;
            await Atender(piloto, caixa.ApresentadorMarket(), retomada: false, confirmouSaida: true);
            return true;
        }
        catch (OperationCanceledException) { return false; }
        catch (Exception erro)
        {
            CheckpointJogo.DiagnosticarFalha("Market dynamic exit", erro, caixa);
            return false;
        }
    }

    internal static async Task Atender(CheckpointDinamicoEditor piloto, ApresentadorDinamico ator,
        bool retomada, bool confirmouSaida = false)
    {
        int visita = SessaoCenario.Atual.Versao;
        using var vida = CancellationTokenSource.CreateLinkedTokenSource(piloto.Token, ator.Npc.destroyCancellationToken);
        var token = vida.Token;
        string npc = ator.Npc.CheckpointNpcKey;
        void Validar()
        {
            token.ThrowIfCancellationRequested();
            if (ator.Npc == null || !SessaoCenario.Atual.Permite("Market", visita))
                throw new OperationCanceledException();
        }
        try
        {
            Validar();
            if (!retomada && !confirmouSaida && !PodeAtender(ator.Npc))
                throw new OperationCanceledException();
            if ((string)piloto.Estado?["snapshot"]?["cursor"] == Shop)
            {
                GameProgress.EstaEmDialogo = true;
                await piloto.Registrar(new JObject { ["kind"] = "market_select", ["step_id"] = Shop, ["npc"] = npc }, token);
            }

            var estado = piloto.Estado;
            var snapshot = (JObject)estado["snapshot"];
            string cursor = (string)snapshot["cursor"];
            if (cursor == null || piloto.RevisaoDeCenarioPronta(snapshot))
            {
                await piloto.ContinuarTrilha(token);
                return;
            }
            string Contexto(string fala) => Contextualizar(fala, snapshot);
            var roteiro = RoteiroDinamico.ValidarManifesto(piloto.Manifesto, (string)estado["script_digest"], Contexto);
            if (roteiro.NpcDaEtapa(cursor) != npc) throw new InvalidDataException("Checkpoint de outro atendimento.");
            var passos = (JArray)piloto.Manifesto["steps"];
            int inicio = passos.IndexOf(passos.FirstOrDefault(p => (string)p["step_id"] == Inicio(npc)));
            string contextoExercicio = passos.Skip(inicio).TakeWhile(p => (string)p["step_id"] != cursor)
                .Where(p => (string)p["kind"] == "line").Select(p => Contexto((string)p["text"])).LastOrDefault();
            ator.Npc.ultimaFraseDita = contextoExercicio ?? "";
            GameProgress.EstaEmDialogo = true;
            ator.Travar();
            if (retomada)
            {
                if (PassoComPoseLivre(cursor))
                    RestaurarPose(snapshot, cursor);
                else
                {
                    Buscar<ModalSelecaoCenario>()?.PosicionarJuntoAoNpcCheckpoint(ator.Npc);
                    await ator.Enquadrar();
                }
            }
            Validar();

            var avaliacao = AvaliacaoRoteiroDinamico.RestaurarEmTeste(roteiro, estado);
            var revisao = RevisaoManager.Instance;
            if (revisao == null) throw new InvalidOperationException("Revisão do Market indisponível.");
            void Barra() => ProgressoNivelManager.Instance?.AtualizarVisual(piloto.Aproveitamento(avaliacao));

            var acoes = new Dictionary<string, Func<Task>>();
            foreach (var passo in passos.Where(p => (string)p["kind"] == "action"))
            {
                string id = (string)passo["step_id"];
                acoes[id] = async () =>
                {
                    Validar();
                    const string entrega = "market.bakery.pickup.";
                    const string rota = "market.shelf.route.";
                    if (id == Inicio(npc))
                        Emitir("npc_interagido", npc);
                    else if (id.StartsWith(entrega, StringComparison.Ordinal))
                    {
                        string produto = id.Substring(entrega.Length);
                        bool falar = produto != "sourdough" && !(produto == "sandwich"
                            && (string)piloto.Manifesto["level"] is "A1" or "A1-A2");
                        await ((BakeryNPC)ator.Npc).EntregarProdutoPiloto(produto, falar);
                    }
                    else if (id.StartsWith(rota, StringComparison.Ordinal))
                        await ((ShelfNPC)ator.Npc).SeguirParadaPiloto(id.EndsWith(".1", StringComparison.Ordinal) ? 1 : 2);
                    else if (id == "market.shelf.release")
                        ((ShelfNPC)ator.Npc).LiberarProdutosPiloto();
                    else if (id == "market.cashier.counter")
                        await ((CashierNPC)ator.Npc).MostrarBalcaoPiloto();
                    else if (id == "market.cashier.chocolate")
                        await ((CashierNPC)ator.Npc).PegarChocolatePiloto();
                    else if (id == Exit && !confirmouSaida)
                        throw new InvalidOperationException("A saída física do Market precisa ser confirmada.");
                    Validar();
                };
            }
            acoes[Review] = () => revisao.ApresentarRevisaoDinamicaEmTeste(ator.Npc, ator.Modal, ator.Legenda,
                avaliacao, Barra, token, piloto, id => Apresentador(roteiro.NpcDaEtapa(id)));

            revisao.IniciarCenario("Market");
            Barra();
            string fim = Prefixo(npc) + ".finished";
            await roteiro.ExecutarTrecho(async (id, fala) =>
            {
                Validar();
                contextoExercicio = fala;
                bool ocultar = id == "market.cashier.line.0" && (string)piloto.Manifesto["level"] is "A1" or "A2";
                await ator.Falar(fala, ocultar);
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
                if (id == Review)
                {
                    await piloto.ContinuarTrilha(token);
                    return;
                }
                if ((string)piloto.Estado?["snapshot"]?["cursor"] == id)
                    await piloto.Registrar(new JObject { ["kind"] = "advance", ["step_id"] = id }, token);
                if (id != fim) return;
                Emitir("conversa_encerrada", npc);
                if (npc == Bakery) GameProgress.Instance.falouPadaria = true;
                if (npc == Shelf) GameProgress.Instance.falouAtendente = true;
                if (ator.Npc is CashierNPC caixa)
                {
                    Emitir("marco_fluxo", "sacola_liberada");
                    caixa.RestaurarCaixaPiloto(true, Marco(piloto.Estado?["snapshot"] as JObject, "market.cashier.chocolate"), true, false);
                }
                await piloto.SalvarManual(token, reprocessarPendente: false);
            }, pararDepois: id => id == fim);
        }
        catch (Exception erro) when (!retomada && !confirmouSaida && erro is not OperationCanceledException)
        {
            CheckpointJogo.DiagnosticarFalha("Market dynamic pilot", erro, ator.Npc);
            throw new OperationCanceledException("Atendimento interrompido.", erro);
        }
        finally
        {
            if (ator.Npc != null && SessaoCenario.Atual.Permite("Market", visita) && CheckpointJogo.Instance == null)
            {
                ator.Limpar();
                if (ator.Modal != null) ator.Modal.Fechar();
                GameProgress.EstaEmDialogo = false;
                ator.Liberar();
            }
        }
    }
}

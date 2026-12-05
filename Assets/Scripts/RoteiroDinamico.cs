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
#endif

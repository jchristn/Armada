from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.black_box_conflicting_mission import BlackBoxConflictingMission
    from ..models.black_box_digest import BlackBoxDigest
    from ..models.conversation_black_box_follow_up import ConversationBlackBoxFollowUp
    from ..models.conversation_black_box_recommendation import ConversationBlackBoxRecommendation


T = TypeVar("T", bound="ConversationBlackBoxCard")

_WIRE_NAMES = camel_names(
    "Digest",
    "ConflictingMissions",
    "ConflictedFiles",
    "Recommendations",
    "FollowUps",
    "NoteCount",
    "Fingerprint",
)


@_attrs_define
class ConversationBlackBoxCard:
    """
    Attributes:
        digest (BlackBoxDigest):
        conflicting_missions (list[BlackBoxConflictingMission]):
        conflicted_files (list[str]):
        recommendations (list[ConversationBlackBoxRecommendation]):
        follow_ups (list[ConversationBlackBoxFollowUp]):
        note_count (int):
        fingerprint (None | str | Unset):
    """

    digest: BlackBoxDigest
    conflicting_missions: list[BlackBoxConflictingMission]
    conflicted_files: list[str]
    recommendations: list[ConversationBlackBoxRecommendation]
    follow_ups: list[ConversationBlackBoxFollowUp]
    note_count: int
    fingerprint: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        digest = self.digest.to_dict()

        conflicting_missions = []
        for conflicting_missions_item_data in self.conflicting_missions:
            conflicting_missions_item = conflicting_missions_item_data.to_dict()
            conflicting_missions.append(conflicting_missions_item)

        conflicted_files = self.conflicted_files

        recommendations = []
        for recommendations_item_data in self.recommendations:
            recommendations_item = recommendations_item_data.to_dict()
            recommendations.append(recommendations_item)

        follow_ups = []
        for follow_ups_item_data in self.follow_ups:
            follow_ups_item = follow_ups_item_data.to_dict()
            follow_ups.append(follow_ups_item)

        note_count = self.note_count

        fingerprint: None | str | Unset
        if isinstance(self.fingerprint, Unset):
            fingerprint = UNSET
        else:
            fingerprint = self.fingerprint

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Digest": digest,
                "ConflictingMissions": conflicting_missions,
                "ConflictedFiles": conflicted_files,
                "Recommendations": recommendations,
                "FollowUps": follow_ups,
                "NoteCount": note_count,
            }
        )
        if fingerprint is not UNSET:
            field_dict["Fingerprint"] = fingerprint

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.black_box_conflicting_mission import BlackBoxConflictingMission  # noqa: PLC0415
        from ..models.black_box_digest import BlackBoxDigest  # noqa: PLC0415
        from ..models.conversation_black_box_follow_up import ConversationBlackBoxFollowUp  # noqa: PLC0415
        from ..models.conversation_black_box_recommendation import ConversationBlackBoxRecommendation  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        digest = BlackBoxDigest.from_dict(d.pop("Digest"))

        conflicting_missions = []
        _conflicting_missions = d.pop("ConflictingMissions")
        for conflicting_missions_item_data in _conflicting_missions:
            conflicting_missions_item = BlackBoxConflictingMission.from_dict(conflicting_missions_item_data)

            conflicting_missions.append(conflicting_missions_item)

        conflicted_files = cast(list[str], d.pop("ConflictedFiles"))

        recommendations = []
        _recommendations = d.pop("Recommendations")
        for recommendations_item_data in _recommendations:
            recommendations_item = ConversationBlackBoxRecommendation.from_dict(recommendations_item_data)

            recommendations.append(recommendations_item)

        follow_ups = []
        _follow_ups = d.pop("FollowUps")
        for follow_ups_item_data in _follow_ups:
            follow_ups_item = ConversationBlackBoxFollowUp.from_dict(follow_ups_item_data)

            follow_ups.append(follow_ups_item)

        note_count = d.pop("NoteCount")

        def _parse_fingerprint(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        fingerprint = _parse_fingerprint(d.pop("Fingerprint", UNSET))

        conversation_black_box_card = cls(
            digest=digest,
            conflicting_missions=conflicting_missions,
            conflicted_files=conflicted_files,
            recommendations=recommendations,
            follow_ups=follow_ups,
            note_count=note_count,
            fingerprint=fingerprint,
        )

        conversation_black_box_card.additional_properties = d
        return conversation_black_box_card

    @property
    def additional_keys(self) -> list[str]:
        return list(self.additional_properties.keys())

    def __getitem__(self, key: str) -> Any:
        return self.additional_properties[key]

    def __setitem__(self, key: str, value: Any) -> None:
        self.additional_properties[key] = value

    def __delitem__(self, key: str) -> None:
        del self.additional_properties[key]

    def __contains__(self, key: str) -> bool:
        return key in self.additional_properties

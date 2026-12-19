from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="MissionReviewDecisionRequest")

_WIRE_NAMES = camel_names(
    "Comment",
    "SeenReviewUtc",
    "Conditional",
    "Action",
)


@_attrs_define
class MissionReviewDecisionRequest:
    """
    Attributes:
        comment (None | str | Unset):
        seen_review_utc (datetime.datetime | None | Unset):
        conditional (bool | Unset):
        action (None | str | Unset):
    """

    comment: None | str | Unset = UNSET
    seen_review_utc: datetime.datetime | None | Unset = UNSET
    conditional: bool | Unset = UNSET
    action: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        comment: None | str | Unset
        if isinstance(self.comment, Unset):
            comment = UNSET
        else:
            comment = self.comment

        seen_review_utc: None | str | Unset
        if isinstance(self.seen_review_utc, Unset):
            seen_review_utc = UNSET
        elif isinstance(self.seen_review_utc, datetime.datetime):
            seen_review_utc = utc_text(self.seen_review_utc)
        else:
            seen_review_utc = self.seen_review_utc

        conditional = self.conditional

        action: None | str | Unset
        if isinstance(self.action, Unset):
            action = UNSET
        else:
            action = self.action

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if comment is not UNSET:
            field_dict["Comment"] = comment
        if seen_review_utc is not UNSET:
            field_dict["SeenReviewUtc"] = seen_review_utc
        if conditional is not UNSET:
            field_dict["Conditional"] = conditional
        if action is not UNSET:
            field_dict["Action"] = action

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_comment(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        comment = _parse_comment(d.pop("Comment", UNSET))

        def _parse_seen_review_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                seen_review_utc_type_0 = datetime.datetime.fromisoformat(data)

                return seen_review_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        seen_review_utc = _parse_seen_review_utc(d.pop("SeenReviewUtc", UNSET))

        conditional = d.pop("Conditional", UNSET)

        def _parse_action(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        action = _parse_action(d.pop("Action", UNSET))

        mission_review_decision_request = cls(
            comment=comment,
            seen_review_utc=seen_review_utc,
            conditional=conditional,
            action=action,
        )

        mission_review_decision_request.additional_properties = d
        return mission_review_decision_request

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

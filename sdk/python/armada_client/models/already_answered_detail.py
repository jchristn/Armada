from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.answerer_kind_enum import AnswererKindEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="AlreadyAnsweredDetail")

_WIRE_NAMES = camel_names(
    "Code",
    "Moved",
    "Answer",
    "AnsweredByUserId",
    "AnsweredByEmployeeId",
    "AnsweredByKind",
    "AnsweredByName",
    "AnsweredUtc",
)


@_attrs_define
class AlreadyAnsweredDetail:
    """
    Attributes:
        code (str):
        moved (None | str | Unset):
        answer (None | str | Unset):
        answered_by_user_id (None | str | Unset):
        answered_by_employee_id (None | str | Unset):
        answered_by_kind (AnswererKindEnum | None | Unset):
        answered_by_name (None | str | Unset):
        answered_utc (datetime.datetime | None | Unset):
    """

    code: str
    moved: None | str | Unset = UNSET
    answer: None | str | Unset = UNSET
    answered_by_user_id: None | str | Unset = UNSET
    answered_by_employee_id: None | str | Unset = UNSET
    answered_by_kind: AnswererKindEnum | None | Unset = UNSET
    answered_by_name: None | str | Unset = UNSET
    answered_utc: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        code = self.code

        moved: None | str | Unset
        if isinstance(self.moved, Unset):
            moved = UNSET
        else:
            moved = self.moved

        answer: None | str | Unset
        if isinstance(self.answer, Unset):
            answer = UNSET
        else:
            answer = self.answer

        answered_by_user_id: None | str | Unset
        if isinstance(self.answered_by_user_id, Unset):
            answered_by_user_id = UNSET
        else:
            answered_by_user_id = self.answered_by_user_id

        answered_by_employee_id: None | str | Unset
        if isinstance(self.answered_by_employee_id, Unset):
            answered_by_employee_id = UNSET
        else:
            answered_by_employee_id = self.answered_by_employee_id

        answered_by_kind: None | str | Unset
        if isinstance(self.answered_by_kind, Unset):
            answered_by_kind = UNSET
        elif isinstance(self.answered_by_kind, AnswererKindEnum):
            answered_by_kind = self.answered_by_kind.value
        else:
            answered_by_kind = self.answered_by_kind

        answered_by_name: None | str | Unset
        if isinstance(self.answered_by_name, Unset):
            answered_by_name = UNSET
        else:
            answered_by_name = self.answered_by_name

        answered_utc: None | str | Unset
        if isinstance(self.answered_utc, Unset):
            answered_utc = UNSET
        elif isinstance(self.answered_utc, datetime.datetime):
            answered_utc = utc_text(self.answered_utc)
        else:
            answered_utc = self.answered_utc

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Code": code,
            }
        )
        if moved is not UNSET:
            field_dict["Moved"] = moved
        if answer is not UNSET:
            field_dict["Answer"] = answer
        if answered_by_user_id is not UNSET:
            field_dict["AnsweredByUserId"] = answered_by_user_id
        if answered_by_employee_id is not UNSET:
            field_dict["AnsweredByEmployeeId"] = answered_by_employee_id
        if answered_by_kind is not UNSET:
            field_dict["AnsweredByKind"] = answered_by_kind
        if answered_by_name is not UNSET:
            field_dict["AnsweredByName"] = answered_by_name
        if answered_utc is not UNSET:
            field_dict["AnsweredUtc"] = answered_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        code = d.pop("Code")

        def _parse_moved(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        moved = _parse_moved(d.pop("Moved", UNSET))

        def _parse_answer(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        answer = _parse_answer(d.pop("Answer", UNSET))

        def _parse_answered_by_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        answered_by_user_id = _parse_answered_by_user_id(d.pop("AnsweredByUserId", UNSET))

        def _parse_answered_by_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        answered_by_employee_id = _parse_answered_by_employee_id(d.pop("AnsweredByEmployeeId", UNSET))

        def _parse_answered_by_kind(data: object) -> AnswererKindEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                answered_by_kind_type_0 = AnswererKindEnum(data)

                return answered_by_kind_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(AnswererKindEnum | None | Unset, data)

        answered_by_kind = _parse_answered_by_kind(d.pop("AnsweredByKind", UNSET))

        def _parse_answered_by_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        answered_by_name = _parse_answered_by_name(d.pop("AnsweredByName", UNSET))

        def _parse_answered_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                answered_utc_type_0 = datetime.datetime.fromisoformat(data)

                return answered_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        answered_utc = _parse_answered_utc(d.pop("AnsweredUtc", UNSET))

        already_answered_detail = cls(
            code=code,
            moved=moved,
            answer=answer,
            answered_by_user_id=answered_by_user_id,
            answered_by_employee_id=answered_by_employee_id,
            answered_by_kind=answered_by_kind,
            answered_by_name=answered_by_name,
            answered_utc=answered_utc,
        )

        already_answered_detail.additional_properties = d
        return already_answered_detail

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

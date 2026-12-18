from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.lendable_approval_enum import LendableApprovalEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="LentApprovalInput")

_WIRE_NAMES = camel_names(
    "Kind",
    "VesselId",
    "ExpiresUtc",
    "LentByUserId",
    "LentUtc",
    "LastUsedUtc",
)


@_attrs_define
class LentApprovalInput:
    """
    Attributes:
        kind (LendableApprovalEnum | Unset):
        vessel_id (None | str | Unset):
        expires_utc (datetime.datetime | None | Unset):
        lent_by_user_id (None | str | Unset):
        lent_utc (datetime.datetime | None | Unset):
        last_used_utc (datetime.datetime | None | Unset):
    """

    kind: LendableApprovalEnum | Unset = UNSET
    vessel_id: None | str | Unset = UNSET
    expires_utc: datetime.datetime | None | Unset = UNSET
    lent_by_user_id: None | str | Unset = UNSET
    lent_utc: datetime.datetime | None | Unset = UNSET
    last_used_utc: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        kind: str | Unset = UNSET
        if not isinstance(self.kind, Unset):
            kind = self.kind.value

        vessel_id: None | str | Unset
        if isinstance(self.vessel_id, Unset):
            vessel_id = UNSET
        else:
            vessel_id = self.vessel_id

        expires_utc: None | str | Unset
        if isinstance(self.expires_utc, Unset):
            expires_utc = UNSET
        elif isinstance(self.expires_utc, datetime.datetime):
            expires_utc = utc_text(self.expires_utc)
        else:
            expires_utc = self.expires_utc

        lent_by_user_id: None | str | Unset
        if isinstance(self.lent_by_user_id, Unset):
            lent_by_user_id = UNSET
        else:
            lent_by_user_id = self.lent_by_user_id

        lent_utc: None | str | Unset
        if isinstance(self.lent_utc, Unset):
            lent_utc = UNSET
        elif isinstance(self.lent_utc, datetime.datetime):
            lent_utc = utc_text(self.lent_utc)
        else:
            lent_utc = self.lent_utc

        last_used_utc: None | str | Unset
        if isinstance(self.last_used_utc, Unset):
            last_used_utc = UNSET
        elif isinstance(self.last_used_utc, datetime.datetime):
            last_used_utc = utc_text(self.last_used_utc)
        else:
            last_used_utc = self.last_used_utc

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if kind is not UNSET:
            field_dict["Kind"] = kind
        if vessel_id is not UNSET:
            field_dict["VesselId"] = vessel_id
        if expires_utc is not UNSET:
            field_dict["ExpiresUtc"] = expires_utc
        if lent_by_user_id is not UNSET:
            field_dict["LentByUserId"] = lent_by_user_id
        if lent_utc is not UNSET:
            field_dict["LentUtc"] = lent_utc
        if last_used_utc is not UNSET:
            field_dict["LastUsedUtc"] = last_used_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        _kind = d.pop("Kind", UNSET)
        kind: LendableApprovalEnum | Unset
        if isinstance(_kind, Unset):
            kind = UNSET
        else:
            kind = LendableApprovalEnum(_kind)

        def _parse_vessel_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        vessel_id = _parse_vessel_id(d.pop("VesselId", UNSET))

        def _parse_expires_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                expires_utc_type_0 = datetime.datetime.fromisoformat(data)

                return expires_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        expires_utc = _parse_expires_utc(d.pop("ExpiresUtc", UNSET))

        def _parse_lent_by_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        lent_by_user_id = _parse_lent_by_user_id(d.pop("LentByUserId", UNSET))

        def _parse_lent_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                lent_utc_type_0 = datetime.datetime.fromisoformat(data)

                return lent_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        lent_utc = _parse_lent_utc(d.pop("LentUtc", UNSET))

        def _parse_last_used_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                last_used_utc_type_0 = datetime.datetime.fromisoformat(data)

                return last_used_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        last_used_utc = _parse_last_used_utc(d.pop("LastUsedUtc", UNSET))

        lent_approval_input = cls(
            kind=kind,
            vessel_id=vessel_id,
            expires_utc=expires_utc,
            lent_by_user_id=lent_by_user_id,
            lent_utc=lent_utc,
            last_used_utc=last_used_utc,
        )

        lent_approval_input.additional_properties = d
        return lent_approval_input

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

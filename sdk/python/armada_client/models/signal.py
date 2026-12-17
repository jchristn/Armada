from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.signal_type_enum import SignalTypeEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="Signal")

_WIRE_NAMES = camel_names(
    "Id",
    "Type",
    "Read",
    "CreatedUtc",
    "TenantId",
    "UserId",
    "FromCaptainId",
    "ToCaptainId",
    "Payload",
)


@_attrs_define
class Signal:
    """
    Attributes:
        id (str):
        type_ (SignalTypeEnum):
        read (bool):
        created_utc (datetime.datetime):
        tenant_id (None | str | Unset):
        user_id (None | str | Unset):
        from_captain_id (None | str | Unset):
        to_captain_id (None | str | Unset):
        payload (None | str | Unset):
    """

    id: str
    type_: SignalTypeEnum
    read: bool
    created_utc: datetime.datetime
    tenant_id: None | str | Unset = UNSET
    user_id: None | str | Unset = UNSET
    from_captain_id: None | str | Unset = UNSET
    to_captain_id: None | str | Unset = UNSET
    payload: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        type_ = self.type_.value

        read = self.read

        created_utc = utc_text(self.created_utc)

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        user_id: None | str | Unset
        if isinstance(self.user_id, Unset):
            user_id = UNSET
        else:
            user_id = self.user_id

        from_captain_id: None | str | Unset
        if isinstance(self.from_captain_id, Unset):
            from_captain_id = UNSET
        else:
            from_captain_id = self.from_captain_id

        to_captain_id: None | str | Unset
        if isinstance(self.to_captain_id, Unset):
            to_captain_id = UNSET
        else:
            to_captain_id = self.to_captain_id

        payload: None | str | Unset
        if isinstance(self.payload, Unset):
            payload = UNSET
        else:
            payload = self.payload

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "Type": type_,
                "Read": read,
                "CreatedUtc": created_utc,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if user_id is not UNSET:
            field_dict["UserId"] = user_id
        if from_captain_id is not UNSET:
            field_dict["FromCaptainId"] = from_captain_id
        if to_captain_id is not UNSET:
            field_dict["ToCaptainId"] = to_captain_id
        if payload is not UNSET:
            field_dict["Payload"] = payload

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        type_ = SignalTypeEnum(d.pop("Type"))

        read = d.pop("Read")

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        def _parse_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        user_id = _parse_user_id(d.pop("UserId", UNSET))

        def _parse_from_captain_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        from_captain_id = _parse_from_captain_id(d.pop("FromCaptainId", UNSET))

        def _parse_to_captain_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        to_captain_id = _parse_to_captain_id(d.pop("ToCaptainId", UNSET))

        def _parse_payload(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        payload = _parse_payload(d.pop("Payload", UNSET))

        signal = cls(
            id=id,
            type_=type_,
            read=read,
            created_utc=created_utc,
            tenant_id=tenant_id,
            user_id=user_id,
            from_captain_id=from_captain_id,
            to_captain_id=to_captain_id,
            payload=payload,
        )

        signal.additional_properties = d
        return signal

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

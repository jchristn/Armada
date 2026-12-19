from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="Reveal")

_WIRE_NAMES = camel_names(
    "Id",
    "TenantId",
    "RevealedByUserId",
    "SubjectKind",
    "SubjectId",
    "Reason",
    "CreatedUtc",
    "OwnerUserId",
    "TokenId",
    "ScopedByUserId",
    "HarborId",
    "Client",
    "Address",
)


@_attrs_define
class Reveal:
    """
    Attributes:
        id (str):
        tenant_id (str):
        revealed_by_user_id (str):
        subject_kind (str):
        subject_id (str):
        reason (str):
        created_utc (datetime.datetime):
        owner_user_id (None | str | Unset):
        token_id (None | str | Unset):
        scoped_by_user_id (None | str | Unset):
        harbor_id (None | str | Unset):
        client (None | str | Unset):
        address (None | str | Unset):
    """

    id: str
    tenant_id: str
    revealed_by_user_id: str
    subject_kind: str
    subject_id: str
    reason: str
    created_utc: datetime.datetime
    owner_user_id: None | str | Unset = UNSET
    token_id: None | str | Unset = UNSET
    scoped_by_user_id: None | str | Unset = UNSET
    harbor_id: None | str | Unset = UNSET
    client: None | str | Unset = UNSET
    address: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        tenant_id = self.tenant_id

        revealed_by_user_id = self.revealed_by_user_id

        subject_kind = self.subject_kind

        subject_id = self.subject_id

        reason = self.reason

        created_utc = utc_text(self.created_utc)

        owner_user_id: None | str | Unset
        if isinstance(self.owner_user_id, Unset):
            owner_user_id = UNSET
        else:
            owner_user_id = self.owner_user_id

        token_id: None | str | Unset
        if isinstance(self.token_id, Unset):
            token_id = UNSET
        else:
            token_id = self.token_id

        scoped_by_user_id: None | str | Unset
        if isinstance(self.scoped_by_user_id, Unset):
            scoped_by_user_id = UNSET
        else:
            scoped_by_user_id = self.scoped_by_user_id

        harbor_id: None | str | Unset
        if isinstance(self.harbor_id, Unset):
            harbor_id = UNSET
        else:
            harbor_id = self.harbor_id

        client: None | str | Unset
        if isinstance(self.client, Unset):
            client = UNSET
        else:
            client = self.client

        address: None | str | Unset
        if isinstance(self.address, Unset):
            address = UNSET
        else:
            address = self.address

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "TenantId": tenant_id,
                "RevealedByUserId": revealed_by_user_id,
                "SubjectKind": subject_kind,
                "SubjectId": subject_id,
                "Reason": reason,
                "CreatedUtc": created_utc,
            }
        )
        if owner_user_id is not UNSET:
            field_dict["OwnerUserId"] = owner_user_id
        if token_id is not UNSET:
            field_dict["TokenId"] = token_id
        if scoped_by_user_id is not UNSET:
            field_dict["ScopedByUserId"] = scoped_by_user_id
        if harbor_id is not UNSET:
            field_dict["HarborId"] = harbor_id
        if client is not UNSET:
            field_dict["Client"] = client
        if address is not UNSET:
            field_dict["Address"] = address

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        tenant_id = d.pop("TenantId")

        revealed_by_user_id = d.pop("RevealedByUserId")

        subject_kind = d.pop("SubjectKind")

        subject_id = d.pop("SubjectId")

        reason = d.pop("Reason")

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        def _parse_owner_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        owner_user_id = _parse_owner_user_id(d.pop("OwnerUserId", UNSET))

        def _parse_token_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        token_id = _parse_token_id(d.pop("TokenId", UNSET))

        def _parse_scoped_by_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        scoped_by_user_id = _parse_scoped_by_user_id(d.pop("ScopedByUserId", UNSET))

        def _parse_harbor_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        harbor_id = _parse_harbor_id(d.pop("HarborId", UNSET))

        def _parse_client(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        client = _parse_client(d.pop("Client", UNSET))

        def _parse_address(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        address = _parse_address(d.pop("Address", UNSET))

        reveal = cls(
            id=id,
            tenant_id=tenant_id,
            revealed_by_user_id=revealed_by_user_id,
            subject_kind=subject_kind,
            subject_id=subject_id,
            reason=reason,
            created_utc=created_utc,
            owner_user_id=owner_user_id,
            token_id=token_id,
            scoped_by_user_id=scoped_by_user_id,
            harbor_id=harbor_id,
            client=client,
            address=address,
        )

        reveal.additional_properties = d
        return reveal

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

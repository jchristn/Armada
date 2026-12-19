from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.authority_kind_enum import AuthorityKindEnum
from ..models.executive_starting_point_enum import ExecutiveStartingPointEnum
from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.authority_grant_request_input import AuthorityGrantRequestInput
    from ..models.authority_scope_input import AuthorityScopeInput
    from ..models.employee_captain_priority_input import EmployeeCaptainPriorityInput
    from ..models.standing_order_request import StandingOrderRequest


T = TypeVar("T", bound="ExecutiveCreateRequest")

_WIRE_NAMES = camel_names(
    "Name",
    "Title",
    "Description",
    "OwnerUserId",
    "Template",
    "PromptTemplateName",
    "CaptainPriorities",
    "Reach",
    "StartingPoint",
    "ShipBy",
    "HeadcountLimit",
    "Authority",
    "StandingOrder",
    "StartStandingOrder",
    "Reason",
)


@_attrs_define
class ExecutiveCreateRequest:
    """
    Attributes:
        name (None | str | Unset):
        title (None | str | Unset):
        description (None | str | Unset):
        owner_user_id (None | str | Unset):
        template (None | str | Unset):
        prompt_template_name (None | str | Unset):
        captain_priorities (list[EmployeeCaptainPriorityInput] | Unset):
        reach (list[AuthorityScopeInput] | Unset):
        starting_point (ExecutiveStartingPointEnum | None | Unset):
        ship_by (AuthorityKindEnum | None | Unset):
        headcount_limit (int | None | Unset):
        authority (list[AuthorityGrantRequestInput] | Unset):
        standing_order (None | StandingOrderRequest | Unset):
        start_standing_order (bool | Unset):
        reason (None | str | Unset):
    """

    name: None | str | Unset = UNSET
    title: None | str | Unset = UNSET
    description: None | str | Unset = UNSET
    owner_user_id: None | str | Unset = UNSET
    template: None | str | Unset = UNSET
    prompt_template_name: None | str | Unset = UNSET
    captain_priorities: list[EmployeeCaptainPriorityInput] | Unset = UNSET
    reach: list[AuthorityScopeInput] | Unset = UNSET
    starting_point: ExecutiveStartingPointEnum | None | Unset = UNSET
    ship_by: AuthorityKindEnum | None | Unset = UNSET
    headcount_limit: int | None | Unset = UNSET
    authority: list[AuthorityGrantRequestInput] | Unset = UNSET
    standing_order: None | StandingOrderRequest | Unset = UNSET
    start_standing_order: bool | Unset = UNSET
    reason: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.standing_order_request import StandingOrderRequest  # noqa: PLC0415

        name: None | str | Unset
        if isinstance(self.name, Unset):
            name = UNSET
        else:
            name = self.name

        title: None | str | Unset
        if isinstance(self.title, Unset):
            title = UNSET
        else:
            title = self.title

        description: None | str | Unset
        if isinstance(self.description, Unset):
            description = UNSET
        else:
            description = self.description

        owner_user_id: None | str | Unset
        if isinstance(self.owner_user_id, Unset):
            owner_user_id = UNSET
        else:
            owner_user_id = self.owner_user_id

        template: None | str | Unset
        if isinstance(self.template, Unset):
            template = UNSET
        else:
            template = self.template

        prompt_template_name: None | str | Unset
        if isinstance(self.prompt_template_name, Unset):
            prompt_template_name = UNSET
        else:
            prompt_template_name = self.prompt_template_name

        captain_priorities: list[dict[str, Any]] | Unset = UNSET
        if not isinstance(self.captain_priorities, Unset):
            captain_priorities = []
            for captain_priorities_item_data in self.captain_priorities:
                captain_priorities_item = captain_priorities_item_data.to_dict()
                captain_priorities.append(captain_priorities_item)

        reach: list[dict[str, Any]] | Unset = UNSET
        if not isinstance(self.reach, Unset):
            reach = []
            for reach_item_data in self.reach:
                reach_item = reach_item_data.to_dict()
                reach.append(reach_item)

        starting_point: None | str | Unset
        if isinstance(self.starting_point, Unset):
            starting_point = UNSET
        elif isinstance(self.starting_point, ExecutiveStartingPointEnum):
            starting_point = self.starting_point.value
        else:
            starting_point = self.starting_point

        ship_by: None | str | Unset
        if isinstance(self.ship_by, Unset):
            ship_by = UNSET
        elif isinstance(self.ship_by, AuthorityKindEnum):
            ship_by = self.ship_by.value
        else:
            ship_by = self.ship_by

        headcount_limit: int | None | Unset
        if isinstance(self.headcount_limit, Unset):
            headcount_limit = UNSET
        else:
            headcount_limit = self.headcount_limit

        authority: list[dict[str, Any]] | Unset = UNSET
        if not isinstance(self.authority, Unset):
            authority = []
            for authority_item_data in self.authority:
                authority_item = authority_item_data.to_dict()
                authority.append(authority_item)

        standing_order: dict[str, Any] | None | Unset
        if isinstance(self.standing_order, Unset):
            standing_order = UNSET
        elif isinstance(self.standing_order, StandingOrderRequest):
            standing_order = self.standing_order.to_dict()
        else:
            standing_order = self.standing_order

        start_standing_order = self.start_standing_order

        reason: None | str | Unset
        if isinstance(self.reason, Unset):
            reason = UNSET
        else:
            reason = self.reason

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if name is not UNSET:
            field_dict["Name"] = name
        if title is not UNSET:
            field_dict["Title"] = title
        if description is not UNSET:
            field_dict["Description"] = description
        if owner_user_id is not UNSET:
            field_dict["OwnerUserId"] = owner_user_id
        if template is not UNSET:
            field_dict["Template"] = template
        if prompt_template_name is not UNSET:
            field_dict["PromptTemplateName"] = prompt_template_name
        if captain_priorities is not UNSET:
            field_dict["CaptainPriorities"] = captain_priorities
        if reach is not UNSET:
            field_dict["Reach"] = reach
        if starting_point is not UNSET:
            field_dict["StartingPoint"] = starting_point
        if ship_by is not UNSET:
            field_dict["ShipBy"] = ship_by
        if headcount_limit is not UNSET:
            field_dict["HeadcountLimit"] = headcount_limit
        if authority is not UNSET:
            field_dict["Authority"] = authority
        if standing_order is not UNSET:
            field_dict["StandingOrder"] = standing_order
        if start_standing_order is not UNSET:
            field_dict["StartStandingOrder"] = start_standing_order
        if reason is not UNSET:
            field_dict["Reason"] = reason

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.authority_grant_request_input import AuthorityGrantRequestInput  # noqa: PLC0415
        from ..models.authority_scope_input import AuthorityScopeInput  # noqa: PLC0415
        from ..models.employee_captain_priority_input import EmployeeCaptainPriorityInput  # noqa: PLC0415
        from ..models.standing_order_request import StandingOrderRequest  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        name = _parse_name(d.pop("Name", UNSET))

        def _parse_title(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        title = _parse_title(d.pop("Title", UNSET))

        def _parse_description(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        description = _parse_description(d.pop("Description", UNSET))

        def _parse_owner_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        owner_user_id = _parse_owner_user_id(d.pop("OwnerUserId", UNSET))

        def _parse_template(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        template = _parse_template(d.pop("Template", UNSET))

        def _parse_prompt_template_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        prompt_template_name = _parse_prompt_template_name(d.pop("PromptTemplateName", UNSET))

        _captain_priorities = d.pop("CaptainPriorities", UNSET)
        captain_priorities: list[EmployeeCaptainPriorityInput] | Unset = UNSET
        if _captain_priorities is not UNSET:
            captain_priorities = []
            for captain_priorities_item_data in _captain_priorities:
                captain_priorities_item = EmployeeCaptainPriorityInput.from_dict(captain_priorities_item_data)

                captain_priorities.append(captain_priorities_item)

        _reach = d.pop("Reach", UNSET)
        reach: list[AuthorityScopeInput] | Unset = UNSET
        if _reach is not UNSET:
            reach = []
            for reach_item_data in _reach:
                reach_item = AuthorityScopeInput.from_dict(reach_item_data)

                reach.append(reach_item)

        def _parse_starting_point(data: object) -> ExecutiveStartingPointEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                starting_point_type_0 = ExecutiveStartingPointEnum(data)

                return starting_point_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(ExecutiveStartingPointEnum | None | Unset, data)

        starting_point = _parse_starting_point(d.pop("StartingPoint", UNSET))

        def _parse_ship_by(data: object) -> AuthorityKindEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                ship_by_type_0 = AuthorityKindEnum(data)

                return ship_by_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(AuthorityKindEnum | None | Unset, data)

        ship_by = _parse_ship_by(d.pop("ShipBy", UNSET))

        def _parse_headcount_limit(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        headcount_limit = _parse_headcount_limit(d.pop("HeadcountLimit", UNSET))

        _authority = d.pop("Authority", UNSET)
        authority: list[AuthorityGrantRequestInput] | Unset = UNSET
        if _authority is not UNSET:
            authority = []
            for authority_item_data in _authority:
                authority_item = AuthorityGrantRequestInput.from_dict(authority_item_data)

                authority.append(authority_item)

        def _parse_standing_order(data: object) -> None | StandingOrderRequest | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                standing_order_type_0 = StandingOrderRequest.from_dict(data)

                return standing_order_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | StandingOrderRequest | Unset, data)

        standing_order = _parse_standing_order(d.pop("StandingOrder", UNSET))

        start_standing_order = d.pop("StartStandingOrder", UNSET)

        def _parse_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        reason = _parse_reason(d.pop("Reason", UNSET))

        executive_create_request = cls(
            name=name,
            title=title,
            description=description,
            owner_user_id=owner_user_id,
            template=template,
            prompt_template_name=prompt_template_name,
            captain_priorities=captain_priorities,
            reach=reach,
            starting_point=starting_point,
            ship_by=ship_by,
            headcount_limit=headcount_limit,
            authority=authority,
            standing_order=standing_order,
            start_standing_order=start_standing_order,
            reason=reason,
        )

        executive_create_request.additional_properties = d
        return executive_create_request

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

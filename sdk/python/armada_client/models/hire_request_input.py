from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.duty_enum import DutyEnum
from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.authority_grant_request_input import AuthorityGrantRequestInput
    from ..models.employee_captain_priority_input import EmployeeCaptainPriorityInput


T = TypeVar("T", bound="HireRequestInput")

_WIRE_NAMES = camel_names(
    "Name",
    "Title",
    "Description",
    "TemplateId",
    "Duties",
    "Instructions",
    "PromptTemplateName",
    "ParentEmployeeId",
    "DefaultCaptainId",
    "CaptainPriorities",
    "Authority",
    "Reason",
)


@_attrs_define
class HireRequestInput:
    """
    Attributes:
        name (None | str | Unset):
        title (None | str | Unset):
        description (None | str | Unset):
        template_id (None | str | Unset):
        duties (list[DutyEnum] | None | Unset):
        instructions (None | str | Unset):
        prompt_template_name (None | str | Unset):
        parent_employee_id (None | str | Unset):
        default_captain_id (None | str | Unset):
        captain_priorities (list[EmployeeCaptainPriorityInput] | None | Unset):
        authority (list[AuthorityGrantRequestInput] | None | Unset):
        reason (None | str | Unset):
    """

    name: None | str | Unset = UNSET
    title: None | str | Unset = UNSET
    description: None | str | Unset = UNSET
    template_id: None | str | Unset = UNSET
    duties: list[DutyEnum] | None | Unset = UNSET
    instructions: None | str | Unset = UNSET
    prompt_template_name: None | str | Unset = UNSET
    parent_employee_id: None | str | Unset = UNSET
    default_captain_id: None | str | Unset = UNSET
    captain_priorities: list[EmployeeCaptainPriorityInput] | None | Unset = UNSET
    authority: list[AuthorityGrantRequestInput] | None | Unset = UNSET
    reason: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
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

        template_id: None | str | Unset
        if isinstance(self.template_id, Unset):
            template_id = UNSET
        else:
            template_id = self.template_id

        duties: list[str] | None | Unset
        if isinstance(self.duties, Unset):
            duties = UNSET
        elif isinstance(self.duties, list):
            duties = []
            for duties_type_0_item_data in self.duties:
                duties_type_0_item = duties_type_0_item_data.value
                duties.append(duties_type_0_item)

        else:
            duties = self.duties

        instructions: None | str | Unset
        if isinstance(self.instructions, Unset):
            instructions = UNSET
        else:
            instructions = self.instructions

        prompt_template_name: None | str | Unset
        if isinstance(self.prompt_template_name, Unset):
            prompt_template_name = UNSET
        else:
            prompt_template_name = self.prompt_template_name

        parent_employee_id: None | str | Unset
        if isinstance(self.parent_employee_id, Unset):
            parent_employee_id = UNSET
        else:
            parent_employee_id = self.parent_employee_id

        default_captain_id: None | str | Unset
        if isinstance(self.default_captain_id, Unset):
            default_captain_id = UNSET
        else:
            default_captain_id = self.default_captain_id

        captain_priorities: list[dict[str, Any]] | None | Unset
        if isinstance(self.captain_priorities, Unset):
            captain_priorities = UNSET
        elif isinstance(self.captain_priorities, list):
            captain_priorities = []
            for captain_priorities_type_0_item_data in self.captain_priorities:
                captain_priorities_type_0_item = captain_priorities_type_0_item_data.to_dict()
                captain_priorities.append(captain_priorities_type_0_item)

        else:
            captain_priorities = self.captain_priorities

        authority: list[dict[str, Any]] | None | Unset
        if isinstance(self.authority, Unset):
            authority = UNSET
        elif isinstance(self.authority, list):
            authority = []
            for authority_type_0_item_data in self.authority:
                authority_type_0_item = authority_type_0_item_data.to_dict()
                authority.append(authority_type_0_item)

        else:
            authority = self.authority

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
        if template_id is not UNSET:
            field_dict["TemplateId"] = template_id
        if duties is not UNSET:
            field_dict["Duties"] = duties
        if instructions is not UNSET:
            field_dict["Instructions"] = instructions
        if prompt_template_name is not UNSET:
            field_dict["PromptTemplateName"] = prompt_template_name
        if parent_employee_id is not UNSET:
            field_dict["ParentEmployeeId"] = parent_employee_id
        if default_captain_id is not UNSET:
            field_dict["DefaultCaptainId"] = default_captain_id
        if captain_priorities is not UNSET:
            field_dict["CaptainPriorities"] = captain_priorities
        if authority is not UNSET:
            field_dict["Authority"] = authority
        if reason is not UNSET:
            field_dict["Reason"] = reason

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.authority_grant_request_input import AuthorityGrantRequestInput  # noqa: PLC0415
        from ..models.employee_captain_priority_input import EmployeeCaptainPriorityInput  # noqa: PLC0415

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

        def _parse_template_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        template_id = _parse_template_id(d.pop("TemplateId", UNSET))

        def _parse_duties(data: object) -> list[DutyEnum] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                duties_type_0 = []
                _duties_type_0 = data
                for duties_type_0_item_data in _duties_type_0:
                    duties_type_0_item = DutyEnum(duties_type_0_item_data)

                    duties_type_0.append(duties_type_0_item)

                return duties_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[DutyEnum] | None | Unset, data)

        duties = _parse_duties(d.pop("Duties", UNSET))

        def _parse_instructions(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        instructions = _parse_instructions(d.pop("Instructions", UNSET))

        def _parse_prompt_template_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        prompt_template_name = _parse_prompt_template_name(d.pop("PromptTemplateName", UNSET))

        def _parse_parent_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        parent_employee_id = _parse_parent_employee_id(d.pop("ParentEmployeeId", UNSET))

        def _parse_default_captain_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        default_captain_id = _parse_default_captain_id(d.pop("DefaultCaptainId", UNSET))

        def _parse_captain_priorities(data: object) -> list[EmployeeCaptainPriorityInput] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                captain_priorities_type_0 = []
                _captain_priorities_type_0 = data
                for captain_priorities_type_0_item_data in _captain_priorities_type_0:
                    captain_priorities_type_0_item = EmployeeCaptainPriorityInput.from_dict(
                        captain_priorities_type_0_item_data
                    )

                    captain_priorities_type_0.append(captain_priorities_type_0_item)

                return captain_priorities_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[EmployeeCaptainPriorityInput] | None | Unset, data)

        captain_priorities = _parse_captain_priorities(d.pop("CaptainPriorities", UNSET))

        def _parse_authority(data: object) -> list[AuthorityGrantRequestInput] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                authority_type_0 = []
                _authority_type_0 = data
                for authority_type_0_item_data in _authority_type_0:
                    authority_type_0_item = AuthorityGrantRequestInput.from_dict(authority_type_0_item_data)

                    authority_type_0.append(authority_type_0_item)

                return authority_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[AuthorityGrantRequestInput] | None | Unset, data)

        authority = _parse_authority(d.pop("Authority", UNSET))

        def _parse_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        reason = _parse_reason(d.pop("Reason", UNSET))

        hire_request_input = cls(
            name=name,
            title=title,
            description=description,
            template_id=template_id,
            duties=duties,
            instructions=instructions,
            prompt_template_name=prompt_template_name,
            parent_employee_id=parent_employee_id,
            default_captain_id=default_captain_id,
            captain_priorities=captain_priorities,
            authority=authority,
            reason=reason,
        )

        hire_request_input.additional_properties = d
        return hire_request_input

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
